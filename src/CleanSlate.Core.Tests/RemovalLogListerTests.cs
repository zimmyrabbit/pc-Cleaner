using CleanSlate.Core.Removal;

namespace CleanSlate.Core.Tests;

public class RemovalLogListerTests : IDisposable
{
    private readonly string _dir;

    public RemovalLogListerTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "CleanSlateTests_Logs_" + Guid.NewGuid());
        Directory.CreateDirectory(_dir);
    }

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public void List_ReturnsLogsNewestFirst_WithParsedTimestamp()
    {
        File.WriteAllText(Path.Combine(_dir, "20260101_090000.log"), "a");
        File.WriteAllText(Path.Combine(_dir, "20260102_090000.log"), "bb");

        var entries = new RemovalLogLister(_dir).List();

        Assert.Equal(2, entries.Count);
        Assert.Equal("20260102_090000.log", entries[0].FileName);
        Assert.Equal(new DateTime(2026, 1, 2, 9, 0, 0), entries[0].Timestamp);
        Assert.Equal("20260101_090000.log", entries[1].FileName);
    }

    [Fact]
    public void List_ReturnsEmpty_WhenDirectoryMissing()
    {
        var entries = new RemovalLogLister(Path.Combine(_dir, "missing")).List();

        Assert.Empty(entries);
    }
}
