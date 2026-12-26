namespace CleanSlate.Core.Models;

public sealed class InstalledProgram
{
    public required string DisplayName { get; init; }
    public string? Publisher { get; init; }
    public string? DisplayVersion { get; init; }
    public string? InstallDate { get; init; }
    public long? EstimatedSizeKb { get; set; }
    public string? InstallLocation { get; init; }
    public string? UninstallString { get; init; }
    public string? QuietUninstallString { get; init; }
    public bool SystemComponent { get; init; }
    public bool WindowsInstaller { get; init; }
    public string? ParentKeyName { get; init; }
    public required ProgramSource Source { get; init; }

    public Classification Classification { get; set; }
    public string ClassificationReason { get; set; } = "";
    public bool IsHiddenByDefault { get; set; }
    public bool IsSelected { get; set; }

    public string UninstallCommandPreview()
    {
        if (!string.IsNullOrWhiteSpace(QuietUninstallString))
            return QuietUninstallString;

        if (WindowsInstaller && TryExtractMsiGuid(UninstallString, out var guid))
            return $"msiexec /x {guid} /qn /norestart";

        return UninstallString ?? "";
    }

    private static bool TryExtractMsiGuid(string? uninstallString, out string guid)
    {
        guid = "";
        if (string.IsNullOrWhiteSpace(uninstallString))
            return false;

        var start = uninstallString.IndexOf('{');
        var end = uninstallString.IndexOf('}');
        if (start < 0 || end < 0 || end <= start)
            return false;

        guid = uninstallString[start..(end + 1)];
        return true;
    }
}
