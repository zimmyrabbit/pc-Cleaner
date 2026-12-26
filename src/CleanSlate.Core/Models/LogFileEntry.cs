namespace CleanSlate.Core.Models;

public sealed class LogFileEntry
{
    public required string FileName { get; init; }
    public required string FullPath { get; init; }
    public required DateTime? Timestamp { get; init; }
    public required long SizeBytes { get; init; }
}
