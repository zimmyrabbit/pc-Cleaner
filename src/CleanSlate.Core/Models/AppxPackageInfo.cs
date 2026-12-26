namespace CleanSlate.Core.Models;

public sealed class AppxPackageInfo
{
    public required string Name { get; init; }
    public string? PackageFullName { get; init; }
    public string? Publisher { get; init; }
    public bool NonRemovable { get; init; }
    public string? SignatureKind { get; init; }
    public bool IsFramework { get; init; }
    public string? InstallLocation { get; init; }
    public long? SizeBytes { get; set; }

    public Classification Classification { get; set; }
    public string ClassificationReason { get; set; } = "";
    public bool IsSelected { get; set; }
}
