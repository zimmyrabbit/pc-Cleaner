using System.Globalization;
using CleanSlate.Core.Models;

namespace CleanSlate.Core.Removal;

public sealed class RemovalLogLister(string? logDirectory = null)
{
    private readonly string _logDirectory = logDirectory
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CleanSlate", "logs");

    public List<LogFileEntry> List()
    {
        if (!Directory.Exists(_logDirectory))
            return [];

        return Directory.EnumerateFiles(_logDirectory, "*.log")
            .Select(path =>
            {
                var fileName = Path.GetFileName(path);
                var info = new FileInfo(path);
                var timestamp = DateTime.TryParseExact(
                    Path.GetFileNameWithoutExtension(fileName),
                    "yyyyMMdd_HHmmss",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var parsed) ? parsed : (DateTime?)null;

                return new LogFileEntry
                {
                    FileName = fileName,
                    FullPath = path,
                    Timestamp = timestamp,
                    SizeBytes = info.Length
                };
            })
            .OrderByDescending(e => e.Timestamp ?? DateTime.MinValue)
            .ToList();
    }
}
