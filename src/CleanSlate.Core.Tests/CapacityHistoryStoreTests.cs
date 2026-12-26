using CleanSlate.Core.Capacity;
using CleanSlate.Core.Models;

namespace CleanSlate.Core.Tests;

public class CapacityHistoryStoreTests : IDisposable
{
    private readonly string _dir;

    public CapacityHistoryStoreTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "CleanSlateTests_History_" + Guid.NewGuid());
    }

    public void Dispose()
    {
        if (Directory.Exists(_dir))
            Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void LoadLatestBefore_ReturnsNull_WhenNoHistoryExists()
    {
        var store = new CapacityHistoryStore(_dir);

        var result = store.LoadLatestBefore(new DateTime(2026, 1, 2));

        Assert.Null(result);
    }

    [Fact]
    public void SaveThenLoadLatestBefore_ReturnsThePreviousDaysSnapshot()
    {
        var store = new CapacityHistoryStore(_dir);
        var day1 = new DateTime(2026, 1, 1);
        var day2 = new DateTime(2026, 1, 2);

        store.SaveSnapshot(day1, [new FolderSizeEntry { Path = "C:\\Users", SizeBytes = 1000 }]);

        var result = store.LoadLatestBefore(day2);

        Assert.NotNull(result);
        Assert.Equal(1000, result!.Single().SizeBytes);
    }

    [Fact]
    public void BuildDiffs_MatchesByPath_AndReportsNewFoldersAsNoPrevious()
    {
        var current = new List<FolderSizeEntry>
        {
            new() { Path = "C:\\Users", SizeBytes = 1200 },
            new() { Path = "C:\\New", SizeBytes = 300 }
        };
        var previous = new List<FolderSizeEntry>
        {
            new() { Path = "C:\\Users", SizeBytes = 1000 }
        };

        var diffs = CapacityHistoryStore.BuildDiffs(current, previous);

        var users = diffs.Single(d => d.Path == "C:\\Users");
        var newFolder = diffs.Single(d => d.Path == "C:\\New");

        Assert.Equal(200, users.DeltaBytes);
        Assert.Null(newFolder.PreviousSizeBytes);
        Assert.Equal(300, newFolder.DeltaBytes);
    }
}
