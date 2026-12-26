using CleanSlate.Core.Capacity;
using CleanSlate.Core.Models;
using CleanSlate.Core.Removal;
using CleanSlate.Core.Rules;

namespace CleanSlate.Core.Tests;

// 보호 경로는 순수 함수인 PathGuard로만 검증한다 — 실제 시스템 경로를 삭제 함수에 넘기는 테스트는 만들지 않는다.
public class CleanupSafetyTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "CleanSlateTests_Safety_" + Guid.NewGuid());

    public CleanupSafetyTests() => Directory.CreateDirectory(_root);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("temp\\a.txt")]
    [InlineData(@"C:\")]
    [InlineData(@"C:\Windows")]
    [InlineData(@"c:\windows\system32\drivers")]
    [InlineData(@"C:\Users\..\Windows\System32")]
    [InlineData(@"C:\Windows\Temp")]
    [InlineData(@"C:\Users")]
    [InlineData(@"C:\Program Files")]
    [InlineData(@"C:\Program Files\")]
    [InlineData(@"C:\Program Files (x86)")]
    [InlineData(@"C:\Program Files\Common Files")]
    [InlineData(@"C:\Program Files\WindowsApps\SomeApp")]
    [InlineData(@"C:\ProgramData")]
    [InlineData(@"C:\ProgramData\Microsoft\Windows")]
    [InlineData(@"C:\pagefile.sys")]
    [InlineData(@"C:\$WINDOWS.~BT\Sources\install.esd")]
    [InlineData(@"C:\Windows\SoftwareDistribution")]
    [InlineData(@"C:\Windows\SoftwareDistribution\Download")]
    [InlineData(@"C:\Windows\SoftwareDistribution\DataStore\DataStore.edb")]
    [InlineData(@"C:\Users\someone\NTUSER.DAT")]
    [InlineData(@"C:\Users\someone\ntuser.dat.LOG1")]
    public void PathGuard_Blocks(string? path) => Assert.False(PathGuard.IsDeletable(path));

    [Fact]
    public void PathGuard_BlocksUserFoldersThemselves_ButAllowsContents()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        Assert.False(PathGuard.IsDeletable(home));
        Assert.False(PathGuard.IsDeletable(Path.Combine(home, "Downloads")));
        Assert.True(PathGuard.IsDeletable(Path.Combine(home, "Downloads", "movie.mp4")));
        Assert.True(PathGuard.IsDeletable(@"C:\Windows\Temp\x.tmp"));
        Assert.True(PathGuard.IsDeletable(@"C:\Windows\SoftwareDistribution\Download\abc"));
        Assert.True(PathGuard.IsDeletable(@"C:\Program Files\SomeApp"));
    }

    [Fact]
    public void LargeFileScanner_FindsUserFiles_SkipsAppDataSystemFoldersAndSmallFiles()
    {
        Directory.CreateDirectory(Path.Combine(_root, "Videos"));
        Directory.CreateDirectory(Path.Combine(_root, "AppData"));
        Directory.CreateDirectory(Path.Combine(_root, "Windows"));
        File.WriteAllBytes(Path.Combine(_root, "Videos", "big.mp4"), new byte[2000]);
        File.WriteAllBytes(Path.Combine(_root, "Videos", "small.txt"), new byte[10]);
        File.WriteAllBytes(Path.Combine(_root, "AppData", "db.dat"), new byte[2000]);
        File.WriteAllBytes(Path.Combine(_root, "Windows", "sys.dat"), new byte[2000]);

        var files = new LargeFileScanner().Scan(_root, minBytes: 1000);

        Assert.Equal([Path.Combine(_root, "Videos", "big.mp4")], files.Select(f => f.Path));
    }

    [Fact]
    public void WinSxS_IsNotCountedAsReclaimable()
    {
        var item = new CapacityItem { Category = "WinSxS", Description = "", SizeBytes = 100, ActionKind = CapacityActionKind.DismComponentCleanup };

        Assert.Null(item.ReclaimableBytes);
    }

    // 지워도 Windows가 다시 받는 캐시를 비는 공간으로 세면, 정리한 뒤 왜 그대로냐는 말이 나온다.
    [Fact]
    public void UpdateCache_WithPendingUpdate_IsNotRecommendedOrCounted()
    {
        var waiting = CapacityScanner.UpdateCacheItem(_root, 100, ["Windows 11, version 25H2"]);
        var done = CapacityScanner.UpdateCacheItem(_root, 100, []);
        var unknown = CapacityScanner.UpdateCacheItem(_root, 100, null);

        Assert.All([waiting, done, unknown], item => Assert.True(item.UsedByWindowsUpdate));
        Assert.False(waiting.Recommended);
        Assert.Equal(0, waiting.ReclaimableBytes);
        Assert.Contains("Windows 11, version 25H2", waiting.Note);
        Assert.False(unknown.Recommended);
        Assert.True(done.Recommended);
        Assert.Equal(100, done.ReclaimableBytes);
    }

    [Fact]
    public void SharedUpdateCache_OffersOnlyFinishedFiles()
    {
        var cache = SharedUpdateCache.Parse("Paused 2643542016\r\nCaching 1048576\r\nComplete 2097152\r\nDownloading 1048576\r\n\r\n알 수 없는 줄입니다\r\n");
        Assert.Equal(new SharedUpdateCache(Finished: 3145728, Unfinished: 2644590592), cache);

        var items = CapacityScanner.SharedCacheItems(cache).ToList();

        Assert.Equal([3145728, 0], items.Select(i => i.ReclaimableBytes));
        Assert.Equal([true, false], items.Select(i => i.Recommended));
        Assert.Equal(CapacityActionKind.None, items[1].ActionKind);
    }

    // 업데이트 서비스가 답하지 않으면 설치 중일 수 있다. "아니오"나 오류와 똑같이 다루면 설치 중인 파일을 지운다.
    [Fact]
    public void WindowsUpdateAgent_SeparatesNoAnswerFromError()
    {
        var soon = TimeSpan.FromMilliseconds(50);

        Assert.Equal("답", WindowsUpdateAgent.Ask(() => "답", "오류", "답 없음"));
        Assert.Equal("오류", WindowsUpdateAgent.Ask<string>(() => throw new InvalidOperationException(), "오류", "답 없음"));
        Assert.Equal("답 없음", WindowsUpdateAgent.Ask(() => { Thread.Sleep(1000); return "답"; }, "오류", "답 없음", soon));
    }

    [Fact]
    public void RepeatedlyFailingApp_NamesTheAppThatKeepsWritingReports()
    {
        Report(1, "Some.Other.App_1.0.0.0_x64__abc");
        Assert.Null(CapacityScanner.RepeatedlyFailingApp(_root));

        for (var i = 2; i <= 4; i++)
            Report(i, "MicrosoftWindows.Client.WebExperience_526.28801.60.0_neutral_~_cw5n1h2txyewy");
        Assert.Equal("MicrosoftWindows.Client.WebExperience", CapacityScanner.RepeatedlyFailingApp(_root));

        void Report(int id, string package) =>
            File.WriteAllLines(Path.Combine(_root, $"AppxErrorReport_{id}.txt"), [$"Package full name = {package}", "Error = 0x80073CF0"]);
    }

    // 한글 Windows에서 쓰이는 이름. 영어 패턴만 있던 때는 "삭제가능"으로 나왔다.
    [Theory]
    [InlineData("NVIDIA 그래픽 드라이버 511.65")]
    [InlineData("인텔(R) 무선 Bluetooth(R)")]
    [InlineData("인텔(R) 칩셋 장치 소프트웨어")]
    [InlineData("Fresco Logic USB Display Driver")]
    [InlineData("Update for x64-based Windows Systems (KB5001716)")]
    public void KoreanDriverNames_AreProtected(string name)
    {
        var program = new InstalledProgram { DisplayName = name, Source = ProgramSource.RegistryHklm64 };

        ClassificationEngine.Parse(RulesStore.DefaultText()).Classify(program);

        Assert.Equal(Classification.Protected, program.Classification);
    }
}
