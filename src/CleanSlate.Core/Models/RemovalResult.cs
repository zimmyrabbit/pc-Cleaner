namespace CleanSlate.Core.Models;

public enum RemovalOutcome
{
    DryRun,
    Success,
    Failed,
    RebootRequired,
    SkippedProtected
}

public sealed class RemovalResult
{
    public required string DisplayName { get; init; }
    public required RemovalOutcome Outcome { get; init; }
    public string? Command { get; init; }
    public int? ExitCode { get; init; }
    public string? Detail { get; init; }
}
