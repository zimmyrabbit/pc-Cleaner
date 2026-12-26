namespace CleanSlate.Core.Models;

public enum LeftoverKind
{
    InstallLocation,
    AppData,
    LocalAppData
}

public sealed class LeftoverItem
{
    public required string OwnerDisplayName { get; init; }
    public required string Path { get; init; }
    public required LeftoverKind Kind { get; init; }
}
