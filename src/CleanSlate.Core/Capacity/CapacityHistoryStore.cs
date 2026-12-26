using System.Text.Json;
using CleanSlate.Core.Models;

namespace CleanSlate.Core.Capacity;

public sealed class CapacityHistoryStore(string? historyDirectory = null)
{
    private readonly string _historyDirectory = historyDirectory
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CleanSlate", "capacity-history");

    public void SaveSnapshot(DateTime date, IReadOnlyList<FolderSizeEntry> entries)
    {
        Directory.CreateDirectory(_historyDirectory);
        var path = Path.Combine(_historyDirectory, $"{date:yyyyMMdd}.json");
        File.WriteAllText(path, JsonSerializer.Serialize(entries));
    }

    // 오늘보다 앞선 날짜 중 가장 최근 스냅샷을 찾아 비교 기준으로 쓴다. 없으면 null(이전 기록 없음).
    public List<FolderSizeEntry>? LoadLatestBefore(DateTime date)
    {
        if (!Directory.Exists(_historyDirectory))
            return null;

        var todayFileName = $"{date:yyyyMMdd}.json";
        var previous = Directory.EnumerateFiles(_historyDirectory, "*.json")
            .Select(Path.GetFileName)
            .Where(name => name is not null && string.CompareOrdinal(name, todayFileName) < 0)
            .OrderDescending(StringComparer.Ordinal)
            .FirstOrDefault();

        if (previous is null)
            return null;

        var json = File.ReadAllText(Path.Combine(_historyDirectory, previous));
        return JsonSerializer.Deserialize<List<FolderSizeEntry>>(json);
    }

    public static List<FolderDiff> BuildDiffs(IReadOnlyList<FolderSizeEntry> current, List<FolderSizeEntry>? previous)
    {
        var previousByPath = (previous ?? []).ToDictionary(e => e.Path, e => e.SizeBytes);

        return current
            .Select(e => new FolderDiff
            {
                Path = e.Path,
                CurrentSizeBytes = e.SizeBytes,
                PreviousSizeBytes = previousByPath.TryGetValue(e.Path, out var size) ? size : null
            })
            .OrderByDescending(d => d.CurrentSizeBytes)
            .ToList();
    }
}
