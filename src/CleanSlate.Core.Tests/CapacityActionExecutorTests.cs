using CleanSlate.Core.Capacity;
using CleanSlate.Core.Models;
using CleanSlate.Core.Removal;

namespace CleanSlate.Core.Tests;

public class CapacityActionExecutorTests
{
    private sealed class FakeProcessRunner : IProcessRunner
    {
        public int CallCount { get; private set; }
        public string? LastFileName { get; private set; }
        public string? LastArguments { get; private set; }
        public List<string> AllArguments { get; } = [];
        public int ExitCodeToReturn { get; set; } = 0;

        public int Run(string fileName, string arguments)
        {
            CallCount++;
            AllArguments.Add(arguments);
            LastFileName = fileName;
            LastArguments = arguments;
            return ExitCodeToReturn;
        }
    }

    private static CapacityItem MakeItem(CapacityActionKind kind, string? path = null) => new()
    {
        Category = "테스트",
        Description = "테스트 항목",
        Path = path,
        SizeBytes = 0,
        ActionKind = kind
    };

    private sealed class TempCache : IDisposable
    {
        public string Path { get; } = Directory.CreateTempSubdirectory("CleanSlateTests_Cache_").FullName;
        public string File { get; }

        public TempCache()
        {
            File = System.IO.Path.Combine(Path, "package.cab");
            System.IO.File.WriteAllText(File, "x");
        }

        public void Dispose() => Directory.Delete(Path, recursive: true);
    }

    [Fact]
    public void Execute_None_ReturnsFailure_WithoutCallingRunner()
    {
        var runner = new FakeProcessRunner();
        var executor = new CapacityActionExecutor(runner);

        var result = executor.Execute(MakeItem(CapacityActionKind.None));

        Assert.False(result.Success);
        Assert.Equal(0, runner.CallCount);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void Execute_HibernateOff_CallsPowercfg_MapsExitCode(int exitCode, bool expectedSuccess)
    {
        var runner = new FakeProcessRunner { ExitCodeToReturn = exitCode };
        var executor = new CapacityActionExecutor(runner);

        var result = executor.Execute(MakeItem(CapacityActionKind.HibernateOff));

        Assert.Equal(expectedSuccess, result.Success);
        Assert.Equal(1, runner.CallCount);
        Assert.Equal("powercfg.exe", runner.LastFileName);
        Assert.Equal("/h off", runner.LastArguments);
    }

    [Fact]
    public void Execute_DismComponentCleanup_CallsDism()
    {
        var runner = new FakeProcessRunner();
        var executor = new CapacityActionExecutor(runner);

        var result = executor.Execute(MakeItem(CapacityActionKind.DismComponentCleanup));

        Assert.True(result.Success);
        Assert.Equal("Dism.exe", runner.LastFileName);
        Assert.Contains("StartComponentCleanup", runner.LastArguments);
    }

    [Fact]
    public void Execute_WindowsUpdateCacheClear_StopsServiceDeletesAndRestarts()
    {
        using var cache = new TempCache();
        var runner = new FakeProcessRunner();
        var executor = new CapacityActionExecutor(runner, updateIsInstalling: () => false);

        var result = executor.Execute(MakeItem(CapacityActionKind.WindowsUpdateCacheClear, cache.Path));

        Assert.True(result.Success);
        Assert.False(File.Exists(cache.File));
        Assert.Equal("powershell.exe", runner.LastFileName);
        Assert.Collection(runner.AllArguments, a => Assert.Contains("Get-Service wuauserv", a), a => Assert.Contains("Start-Service wuauserv", a));
    }

    [Theory]
    [InlineData(CapacityActionKind.WindowsUpdateCacheClear)]
    [InlineData(CapacityActionKind.DeliveryOptimizationClear)]
    [InlineData(CapacityActionKind.ClearFolderContents)]
    public void Execute_FolderUsedByWindowsUpdate_WhileInstalling_IsSkipped(CapacityActionKind kind)
    {
        using var cache = new TempCache();
        var runner = new FakeProcessRunner();
        var executor = new CapacityActionExecutor(runner, updateIsInstalling: () => true, recycle: _ => Assert.Fail("설치 중에는 옮기면 안 된다."));

        var result = executor.Execute(new CapacityItem { Category = "테스트", Description = "", Path = cache.Path, ActionKind = kind, UsedByWindowsUpdate = true });

        Assert.True(result.Skipped);
        Assert.False(result.Success);
        Assert.True(File.Exists(cache.File));
        Assert.Equal(0, runner.CallCount);
    }

    [Fact]
    public void Execute_WindowsUpdateCacheClear_ServiceDoesNotStop_KeepsFilesAndRestartsService()
    {
        using var cache = new TempCache();
        var runner = new FakeProcessRunner { ExitCodeToReturn = 1 };
        var executor = new CapacityActionExecutor(runner, updateIsInstalling: () => false);

        var result = executor.Execute(MakeItem(CapacityActionKind.WindowsUpdateCacheClear, cache.Path));

        Assert.False(result.Success);
        Assert.True(File.Exists(cache.File));
        Assert.Contains("Start-Service wuauserv", runner.LastArguments);
    }

    [Fact]
    public void Execute_DeliveryOptimizationClear_ReportsWhatWasFreed()
    {
        var runner = new FakeProcessRunner();
        var sizes = new Queue<long>([5L << 30, 1L << 30]);

        var result = new CapacityActionExecutor(runner, sharedCacheBytes: sizes.Dequeue).Execute(MakeItem(CapacityActionKind.DeliveryOptimizationClear));

        Assert.True(result.Success);
        Assert.StartsWith("4.0 GB", result.Message);
        Assert.Contains("Delete-DeliveryOptimizationCache -Force", runner.LastArguments);
    }

    // Windows 명령은 하나도 지우지 못해도 종료 코드 0으로 끝난다. 그대로 "지웠습니다"라고 하면 사용자가 되풀이해 누른다.
    [Fact]
    public void Execute_DeliveryOptimizationClear_NothingFreed_IsNotReportedAsDone()
    {
        var result = new CapacityActionExecutor(new FakeProcessRunner(), sharedCacheBytes: () => 5L << 30).Execute(MakeItem(CapacityActionKind.DeliveryOptimizationClear));

        Assert.False(result.Success);
    }

    [Fact]
    public void Execute_ClearFolderContents_ReportsWhatWasLeft()
    {
        using var cache = new TempCache();
        var locked = Path.Combine(cache.Path, "locked.tmp");
        File.WriteAllText(locked, "x");
        using var _ = File.OpenRead(locked);
        var recycled = new List<string>();
        var executor = new CapacityActionExecutor(new FakeProcessRunner(), recycle: path =>
        {
            recycled.AddRange(Directory.EnumerateFiles(path).Select(f => Path.GetFileName(f)));
            Directory.Delete(path, recursive: true);
        });

        var result = executor.Execute(MakeItem(CapacityActionKind.ClearFolderContents, cache.Path));

        Assert.True(result.Success);
        Assert.Equal([Path.GetFileName(cache.File)], recycled);
        Assert.Equal([locked], result.Left);
        Assert.Contains("사용 중인 파일 1개", result.Message);
    }

    [Fact]
    public void Execute_OneFolderFails_StillCleansTheOthers()
    {
        using var bad = new TempCache();
        using var good = new TempCache();
        var executor = new CapacityActionExecutor(new FakeProcessRunner(), recycle: path =>
        {
            if (path.StartsWith(bad.Path))
                throw new IOException("휴지통이 거절함");
            Directory.Delete(path, recursive: true);
        });

        var result = executor.Execute(new CapacityItem
        {
            Category = "테스트", Description = "여러 폴더", ActionKind = CapacityActionKind.ClearFolderContents, Folders = [bad.Path, good.Path]
        });

        Assert.False(result.Success);
        Assert.Contains("폴더 1개는 지우지 못했습니다: 휴지통이 거절함", result.Message);
        Assert.True(File.Exists(bad.File));
        Assert.False(File.Exists(good.File));
    }

    [Fact]
    public void Execute_DeleteFolderContents_DoesNotUseRecycleBin()
    {
        using var cache = new TempCache();
        var executor = new CapacityActionExecutor(new FakeProcessRunner(), recycle: _ => Assert.Fail("휴지통으로 보내면 안 된다."));

        var result = executor.Execute(MakeItem(CapacityActionKind.DeleteFolderContents, cache.Path));

        Assert.True(result.Success);
        Assert.Empty(Directory.EnumerateFileSystemEntries(cache.Path));
    }

    [Fact]
    public void Execute_EmptyRecycleBin_NoPath_ReturnsFailure_WithoutCallingRunner()
    {
        var runner = new FakeProcessRunner();
        var executor = new CapacityActionExecutor(runner);

        var result = executor.Execute(MakeItem(CapacityActionKind.EmptyRecycleBin, path: null));

        Assert.False(result.Success);
        Assert.Equal(0, runner.CallCount);
    }

    [Fact]
    public void Execute_ClearFolderContents_MissingFolder_ReturnsFailure()
    {
        var runner = new FakeProcessRunner();
        var executor = new CapacityActionExecutor(runner);
        var missingPath = Path.Combine(Path.GetTempPath(), "CleanSlateTests_NoSuchFolder_" + Guid.NewGuid());

        var result = executor.Execute(MakeItem(CapacityActionKind.ClearFolderContents, path: missingPath));

        Assert.False(result.Success);
        Assert.Equal(0, runner.CallCount);
    }
}
