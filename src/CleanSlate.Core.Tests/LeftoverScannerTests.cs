using CleanSlate.Core.Models;
using CleanSlate.Core.Removal;

namespace CleanSlate.Core.Tests;

public class LeftoverScannerTests : IDisposable
{
    private readonly string _appDataRoot;
    private readonly string _localAppDataRoot;

    public LeftoverScannerTests()
    {
        _appDataRoot = Path.Combine(Path.GetTempPath(), "CleanSlateTests_AppData_" + Guid.NewGuid());
        _localAppDataRoot = Path.Combine(Path.GetTempPath(), "CleanSlateTests_LocalAppData_" + Guid.NewGuid());
        Directory.CreateDirectory(_appDataRoot);
        Directory.CreateDirectory(_localAppDataRoot);
    }

    public void Dispose()
    {
        Directory.Delete(_appDataRoot, recursive: true);
        Directory.Delete(_localAppDataRoot, recursive: true);
    }

    [Fact]
    public void Scan_FindsAllThreeLocations_WhenTheyExist()
    {
        var installLocation = Path.Combine(Path.GetTempPath(), "CleanSlateTests_Install_" + Guid.NewGuid());
        Directory.CreateDirectory(installLocation);
        Directory.CreateDirectory(Path.Combine(_appDataRoot, "SomeApp"));
        Directory.CreateDirectory(Path.Combine(_localAppDataRoot, "SomeApp"));

        try
        {
            var scanner = new LeftoverScanner(_appDataRoot, _localAppDataRoot);
            var leftovers = scanner.Scan("SomeApp", installLocation);

            Assert.Equal(3, leftovers.Count);
            Assert.Contains(leftovers, l => l.Kind == LeftoverKind.InstallLocation && l.Path == installLocation);
            Assert.Contains(leftovers, l => l.Kind == LeftoverKind.AppData);
            Assert.Contains(leftovers, l => l.Kind == LeftoverKind.LocalAppData);
        }
        finally
        {
            Directory.Delete(installLocation, recursive: true);
        }
    }

    [Fact]
    public void Scan_ReturnsEmpty_WhenNothingExists()
    {
        var scanner = new LeftoverScanner(_appDataRoot, _localAppDataRoot);

        var leftovers = scanner.Scan("NoSuchApp", installLocation: null);

        Assert.Empty(leftovers);
    }
}
