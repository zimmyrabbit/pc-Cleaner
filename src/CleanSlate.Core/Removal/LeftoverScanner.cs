using CleanSlate.Core.Models;

namespace CleanSlate.Core.Removal;

public sealed class LeftoverScanner
{
    private readonly string _appDataRoot;
    private readonly string _localAppDataRoot;

    public LeftoverScanner(string? appDataRoot = null, string? localAppDataRoot = null)
    {
        _appDataRoot = appDataRoot ?? Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        _localAppDataRoot = localAppDataRoot ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    }

    public List<LeftoverItem> Scan(string displayName, string? installLocation)
    {
        var results = new List<LeftoverItem>();

        if (PathGuard.IsDeletable(installLocation) && Directory.Exists(installLocation))
            results.Add(new LeftoverItem { OwnerDisplayName = displayName, Path = installLocation, Kind = LeftoverKind.InstallLocation });

        var appDataPath = Path.Combine(_appDataRoot, displayName);
        if (PathGuard.IsDeletable(appDataPath) && Directory.Exists(appDataPath))
            results.Add(new LeftoverItem { OwnerDisplayName = displayName, Path = appDataPath, Kind = LeftoverKind.AppData });

        var localAppDataPath = Path.Combine(_localAppDataRoot, displayName);
        if (PathGuard.IsDeletable(localAppDataPath) && Directory.Exists(localAppDataPath))
            results.Add(new LeftoverItem { OwnerDisplayName = displayName, Path = localAppDataPath, Kind = LeftoverKind.LocalAppData });

        return results;
    }
}
