using Microsoft.Win32;
using CleanSlate.Core.Models;

namespace CleanSlate.Core.Scanners;

public sealed class RegistryUninstallScanner
{
    private const string UninstallKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";

    public List<InstalledProgram> Scan()
    {
        var results = new List<InstalledProgram>();

        results.AddRange(ScanHive(RegistryHive.LocalMachine, UninstallKeyPath, ProgramSource.RegistryHklm64));
        results.AddRange(ScanHive(RegistryHive.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall", ProgramSource.RegistryHklmWow6432));
        results.AddRange(ScanHive(RegistryHive.CurrentUser, UninstallKeyPath, ProgramSource.RegistryHkcu));

        return results;
    }

    private static List<InstalledProgram> ScanHive(RegistryHive hive, string keyPath, ProgramSource source)
    {
        var results = new List<InstalledProgram>();

        using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Default);
        using var uninstallKey = baseKey.OpenSubKey(keyPath);
        if (uninstallKey is null)
            return results;

        foreach (var subKeyName in uninstallKey.GetSubKeyNames())
        {
            using var subKey = uninstallKey.OpenSubKey(subKeyName);
            if (subKey is null)
                continue;

            var displayName = subKey.GetValue("DisplayName") as string;
            if (string.IsNullOrWhiteSpace(displayName))
                continue;

            results.Add(new InstalledProgram
            {
                DisplayName = displayName,
                Publisher = subKey.GetValue("Publisher") as string,
                DisplayVersion = subKey.GetValue("DisplayVersion") as string,
                InstallDate = subKey.GetValue("InstallDate") as string,
                EstimatedSizeKb = ToLong(subKey.GetValue("EstimatedSize")),
                InstallLocation = (subKey.GetValue("InstallLocation") as string)?.Trim().Trim('"'),
                UninstallString = subKey.GetValue("UninstallString") as string,
                QuietUninstallString = subKey.GetValue("QuietUninstallString") as string,
                SystemComponent = ToInt(subKey.GetValue("SystemComponent")) == 1,
                WindowsInstaller = ToInt(subKey.GetValue("WindowsInstaller")) == 1,
                ParentKeyName = subKey.GetValue("ParentKeyName") as string,
                Source = source
            });
        }

        return results;
    }

    private static long? ToLong(object? value) => value is null ? null : Convert.ToInt64(value);

    private static int ToInt(object? value) => value is null ? 0 : Convert.ToInt32(value);
}
