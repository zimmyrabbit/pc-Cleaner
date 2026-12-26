namespace CleanSlate.Core.Models;

public sealed class FolderSizeEntry
{
    public required string Path { get; init; }
    public required long SizeBytes { get; init; }
}

public sealed class FolderDiff
{
    public required string Path { get; init; }
    public required long CurrentSizeBytes { get; init; }
    public long? PreviousSizeBytes { get; init; }
    public long DeltaBytes => CurrentSizeBytes - (PreviousSizeBytes ?? 0);
}
