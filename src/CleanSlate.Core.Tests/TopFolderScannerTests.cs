using System.Diagnostics;
using CleanSlate.Core.Capacity;

namespace CleanSlate.Core.Tests;

public class TopFolderScannerTests : IDisposable
{
    private readonly string _root;

    public TopFolderScannerTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "CleanSlateTests_Top_" + Guid.NewGuid());
        Directory.CreateDirectory(Path.Combine(_root, "A", "A1"));
        Directory.CreateDirectory(Path.Combine(_root, "B"));
        File.WriteAllBytes(Path.Combine(_root, "A", "a.bin"), new byte[100]);
        File.WriteAllBytes(Path.Combine(_root, "A", "A1", "a1.bin"), new byte[50]);
        File.WriteAllBytes(Path.Combine(_root, "B", "b.bin"), new byte[20]);
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void Scan_ComputesSizesIncludingNestedFiles_AtEachDepth()
    {
        var entries = new TopFolderScanner().Scan(_root, maxDepth: 2);

        var a = entries.Single(e => e.Path == Path.Combine(_root, "A"));
        var a1 = entries.Single(e => e.Path == Path.Combine(_root, "A", "A1"));
        var b = entries.Single(e => e.Path == Path.Combine(_root, "B"));

        Assert.Equal(150, a.SizeBytes);
        Assert.Equal(50, a1.SizeBytes);
        Assert.Equal(20, b.SizeBytes);
    }

    [Fact]
    public void Scan_DoesNotExceedMaxDepth()
    {
        var entries = new TopFolderScanner().Scan(_root, maxDepth: 1);

        Assert.DoesNotContain(entries, e => e.Path == Path.Combine(_root, "A", "A1"));
    }

    // 받는 중인 업데이트처럼 자리만 잡아 둔 파일. 표시되는 크기로 세면 지워도 비지 않을 공간이 커 보인다.
    [Fact]
    public void Scan_CountsSparseFileByUsedSpace()
    {
        var path = Path.Combine(_root, "B", "download.bin");
        File.WriteAllBytes(path, []);
        using (var fsutil = Process.Start(new ProcessStartInfo("fsutil.exe", $"sparse setflag \"{path}\"") { CreateNoWindow = true })!)
            fsutil.WaitForExit();
        using (var file = File.OpenWrite(path))
            file.SetLength(50 << 20);

        var b = new TopFolderScanner().Scan(_root).Single(e => e.Path == Path.Combine(_root, "B"));

        Assert.InRange(b.SizeBytes, 20, 1 << 20);
    }
}
