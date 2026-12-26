using System.Diagnostics;
using CleanSlate.Core.Removal;

namespace CleanSlate.Core.Tests;

public class FolderCleanerTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "CleanSlateTests_Cleaner_" + Guid.NewGuid());
    private readonly DateTime _lastBoot = DateTime.Now.AddHours(-1);
    private readonly List<string> _sent = [];

    public FolderCleanerTests() => Directory.CreateDirectory(_root);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void Clear_BusyFolder_RemovesOldFiles_KeepsLockedAndRecentOnes()
    {
        var locked = Write(@"app\locked.db", old: true);
        var recent = Write(@"app\data\recent.bin");
        Write(@"app\data\old.log", old: true);
        Write("loose.txt");
        using var _ = File.Open(locked, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete);

        var result = Clear(allowPartial: true);

        Assert.Equal([@"app\data\old.log", "loose.txt"], _sent);
        Assert.Equal([recent, locked], result.Left.Order());
        Assert.Equal([locked], result.InUse);
    }

    [Fact]
    public void Clear_BusyCacheFolder_IsKeptWhole()
    {
        var locked = Write(@"cache\index", old: true);
        var entry = Write(@"cache\entries\1", old: true);
        Write(@"other\2", old: true);
        using var _ = File.OpenRead(locked);

        var result = Clear(allowPartial: false);

        Assert.Equal([@"other\2"], _sent);
        Assert.Equal([entry, locked], result.Left.Order());
    }

    // 실행 중인 exe는 폴더째 이름이 바뀌고 읽기로도 열려서, 잠긴 파일만 찾으면 휴지통으로 보내 버린다.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Clear_KeepsFolderOfRunningProgram(bool readOnly)
    {
        var exe = Write(@"tool\ping.exe");
        File.Copy(Path.Combine(Environment.SystemDirectory, "ping.exe"), exe, overwrite: true);
        new FileInfo(exe).IsReadOnly = readOnly;
        using var program = Process.Start(new ProcessStartInfo(exe, "-n 60 127.0.0.1") { CreateNoWindow = true, WorkingDirectory = Environment.SystemDirectory })!;
        try
        {
            var result = Clear(allowPartial: true);

            Assert.Empty(_sent);
            Assert.Equal([exe], result.InUse);
            Assert.NotEmpty(LockedFiles.UsedBy(result.InUse));
            Assert.Equal(readOnly, new FileInfo(exe).IsReadOnly);
        }
        finally
        {
            program.Kill();
            program.WaitForExit();
            if (File.Exists(exe))
                File.SetAttributes(exe, FileAttributes.Normal);
        }
    }

    [Fact]
    public void Clear_DoesNotTouchFilesBehindJunction()
    {
        var real = Write(@"real\photo.jpg");
        var temp = Directory.CreateDirectory(Path.Combine(_root, "temp")).FullName;
        File.WriteAllText(Path.Combine(temp, "a.tmp"), "x");
        using (var mklink = Process.Start(new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{temp}\\link\" \"{Path.GetDirectoryName(real)}\"") { CreateNoWindow = true })!)
            mklink.WaitForExit();
        Assert.True(File.Exists(Path.Combine(temp, "link", "photo.jpg")));

        FolderCleaner.Clear(temp, FolderCleaner.DeletePermanently, allowPartial: true, _lastBoot);

        Assert.Empty(Directory.EnumerateFileSystemEntries(temp));
        Assert.True(File.Exists(real));
    }

    [Fact]
    public void Clear_WhenSendingFails_PutsEverythingBack()
    {
        Write(@"a\b\1.txt", old: true);
        Write("2.txt");
        var before = Files();

        Assert.Throws<IOException>(() => FolderCleaner.Clear(_root, _ => throw new IOException("휴지통이 거절함"), allowPartial: true, _lastBoot));

        Assert.Equal(before, Files());
    }

    [Fact]
    public void Clear_KeepsRuntimeFilesOfThisApp()
    {
        Write(@".net\CleanSlate\abc\native.dll", old: true);
        Write("old.tmp", old: true);

        Clear(allowPartial: true);

        Assert.Equal(["old.tmp"], _sent);
    }

    [Fact]
    public void DeletePermanently_RemovesReadOnlyFiles()
    {
        File.SetAttributes(Write(@"update\package.cab"), FileAttributes.ReadOnly);

        FolderCleaner.Clear(_root, FolderCleaner.DeletePermanently, allowPartial: true, _lastBoot);

        Assert.Empty(Directory.EnumerateFileSystemEntries(_root));
    }

    // 실제 휴지통 대신, 보내려는 파일 목록만 적고 지운다.
    private CleanResult Clear(bool allowPartial) => FolderCleaner.Clear(_root, bundle =>
    {
        _sent.AddRange(Directory.EnumerateFiles(bundle, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(bundle, f)).Order());
        Directory.Delete(bundle, recursive: true);
    }, allowPartial, _lastBoot);

    private string Write(string relativePath, bool old = false)
    {
        var path = Path.Combine(_root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, relativePath);
        if (old)
        {
            File.SetCreationTime(path, _lastBoot.AddDays(-1));
            File.SetLastWriteTime(path, _lastBoot.AddDays(-1));
        }
        return path;
    }

    private List<string> Files() => Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories).Order().ToList();
}
