using CleanSlate.Core.Rules;
using CleanSlate.Core.Models;

namespace CleanSlate.Core.Tests;

public class ClassificationEngineTests
{
    private static readonly string RulesPath = Path.Combine(AppContext.BaseDirectory, "Data", "protected-rules.json");
    private readonly ClassificationEngine _engine = ClassificationEngine.LoadFromFile(RulesPath);

    private InstalledProgram Make(string displayName, string? publisher = null, bool systemComponent = false, string? parentKeyName = null, bool windowsInstaller = false)
        => new()
        {
            DisplayName = displayName,
            Publisher = publisher,
            SystemComponent = systemComponent,
            ParentKeyName = parentKeyName,
            WindowsInstaller = windowsInstaller,
            Source = ProgramSource.RegistryHklm64
        };

    [Theory]
    // Visual C++ 재배포 패키지
    [InlineData("Microsoft Visual C++ 2015-2022 Redistributable (x64) - 14.38.33135")]
    [InlineData("Microsoft Visual C++ 2008 Redistributable - x86 9.0.30729.6161")]
    // .NET 런타임
    [InlineData("Microsoft .NET 8.0 Runtime - 8.0.4 (x64)")]
    [InlineData("Microsoft Windows Desktop Runtime - 8.0.4 (x64)")]
    [InlineData("Microsoft ASP.NET Core 8.0.4 Shared Framework (x64)")]
    [InlineData(".NET Framework 4.8.1")]
    // WebView2
    [InlineData("Microsoft Edge WebView2 Runtime")]
    // Microsoft Edge
    [InlineData("Microsoft Edge")]
    [InlineData("Microsoft Edge Update")]
    // Windows 업데이트 구성요소
    [InlineData("Microsoft Update Health Tools")]
    [InlineData("Update for Windows 10 for x64-based Systems (KB5001330)")]
    [InlineData("KB5034123")]
    // 그래픽 드라이버
    [InlineData("Intel(R) Graphics Driver")]
    [InlineData("NVIDIA Graphics Driver 551.86")]
    [InlineData("AMD Software Adrenalin Edition")]
    [InlineData("Intel Graphics Command Center")]
    // 오디오 드라이버
    [InlineData("Realtek High Definition Audio Driver")]
    [InlineData("Realtek Audio Console")]
    [InlineData("Dolby Access")]
    [InlineData("Waves MaxxAudio Pro")]
    [InlineData("Conexant SmartAudio HD")]
    // 칩셋/전원/발열
    [InlineData("Intel(R) Chipset Device Software")]
    [InlineData("Intel(R) Management Engine Components")]
    [InlineData("Intel(R) Dynamic Tuning Technology")]
    [InlineData("Intel(R) Innovation Platform Framework")]
    [InlineData("Intel DPTF")]
    [InlineData("AMD Chipset Software")]
    // 저장장치 드라이버
    [InlineData("Intel(R) Rapid Storage Technology driver")]
    [InlineData("Intel(R) Optane(TM) Memory and Storage Management")]
    [InlineData("Intel VMD Controller Driver")]
    // 입력장치
    [InlineData("Intel(R) Serial IO Driver")]
    [InlineData("Synaptics Touchpad Driver")]
    [InlineData("ELAN Input Driver")]
    [InlineData("Dell Precision Touchpad")]
    [InlineData("Generic Touchpad Driver")]
    // 무선/블루투스
    [InlineData("Intel(R) Wireless Bluetooth(R)")]
    [InlineData("Intel(R) PROSet/Wireless Software")]
    [InlineData("Intel(R) Bluetooth Driver")]
    [InlineData("Realtek Bluetooth Driver")]
    [InlineData("Killer Performance Suite")]
    [InlineData("Qualcomm Wi-Fi Driver")]
    // 기타 장치
    [InlineData("Realtek Card Reader Driver")]
    [InlineData("Thunderbolt(TM) Software")]
    [InlineData("Intel(R) USB 3.0 eXtensible Host Controller Driver")]
    [InlineData("Fingerprint Sensor Driver")]
    [InlineData("Windows Hello Face Driver")]
    [InlineData("Camera Sensor Driver")]
    // 제조사 핵심 유틸
    [InlineData("Lenovo Vantage")]
    [InlineData("Lenovo System Interface Foundation")]
    [InlineData("Samsung Settings")]
    [InlineData("Samsung System Support Engine")]
    [InlineData("LG Control Center")]
    [InlineData("HP System Event Utility")]
    [InlineData("HP Hotkey Support")]
    [InlineData("ASUS System Control Interface V2")]
    [InlineData("Dell Power Manager Service")]
    [InlineData("Generic Hotkey Driver")]
    // Windows 기능
    [InlineData("Windows Subsystem for Linux")]
    [InlineData("Microsoft GameInput")]
    [InlineData("DirectX 12 Runtime")]
    // 드라이버 패키지
    [InlineData("Windows Driver Package - Intel Corporation (iaStorAC) SCSIAdapter")]
    [InlineData("Windows 드라이버 패키지 - Fresco Logic (fl2000) AVClass  (11/13/2017 2.1.34054.0)")]
    public void Classify_ReturnsProtected_ForProtectedExamples(string displayName)
    {
        var program = Make(displayName);

        _engine.Classify(program);

        Assert.Equal(Classification.Protected, program.Classification);
        Assert.NotEmpty(program.ClassificationReason);
    }

    [Theory]
    [InlineData("Microsoft Office Professional Plus 2021")]
    [InlineData("Microsoft 365 Apps for enterprise")]
    [InlineData("Microsoft Teams")]
    [InlineData("Some Corp Security Agent")]
    [InlineData("Cisco AnyConnect VPN Client")]
    [InlineData("Some DRM Protector")]
    [InlineData("AhnLab Safe Transaction")]
    [InlineData("ESTsoft ALYac")]
    [InlineData("Genian NAC Agent")]
    [InlineData("Fasoo Enterprise DRM")]
    [InlineData("SoftCamp Document Security")]
    [InlineData("MyASUS")]
    [InlineData("Armoury Crate")]
    [InlineData("Dell SupportAssist")]
    [InlineData("HP Support Assistant")]
    [InlineData("Samsung Update")]
    [InlineData("LG Update")]
    [InlineData("Java 8 Update 401")]
    [InlineData("Python 3.12.3")]
    [InlineData("Node.js")]
    [InlineData("Git version 2.44.0")]
    [InlineData("Docker Desktop")]
    [InlineData("NVIDIA PhysX System Software")]
    [InlineData("Microsoft ODBC Driver 18 for SQL Server")]
    [InlineData("Oracle Instant Client")]
    [InlineData("Veraport")]
    [InlineData("nProtect Online Security")]
    [InlineData("TouchEn nxKey")]
    [InlineData("IPinside Agent")]
    [InlineData("MagicLine4NX")]
    [InlineData("AnySign for Web")]
    public void Classify_ReturnsCaution_ForCautionExamples(string displayName)
    {
        var program = Make(displayName);

        _engine.Classify(program);

        Assert.Equal(Classification.Caution, program.Classification);
        Assert.NotEmpty(program.ClassificationReason);
    }

    [Theory]
    [InlineData("7-Zip 23.01")]
    [InlineData("Notion")]
    [InlineData("KakaoTalk")]
    public void Classify_ReturnsRemovable_ForOrdinaryUserApps(string displayName)
    {
        var program = Make(displayName);

        _engine.Classify(program);

        Assert.Equal(Classification.Removable, program.Classification);
    }

    [Fact]
    public void Classify_ReturnsProtected_AndHidden_ForSystemComponent()
    {
        var program = Make("Some Update Component", systemComponent: true);

        _engine.Classify(program);

        Assert.Equal(Classification.Protected, program.Classification);
        Assert.True(program.IsHiddenByDefault);
    }

    [Fact]
    public void Classify_ReturnsProtected_AndHidden_ForParentKeyName()
    {
        var program = Make("Some Sub Component", parentKeyName: "{PARENT-GUID}");

        _engine.Classify(program);

        Assert.Equal(Classification.Protected, program.Classification);
        Assert.True(program.IsHiddenByDefault);
    }

    [Theory]
    [InlineData("Microsoft.WindowsStore")]
    [InlineData("Microsoft.DesktopAppInstaller")]
    [InlineData("Microsoft.VCLibs.140.00")]
    [InlineData("Microsoft.UI.Xaml.2.8")]
    [InlineData("Microsoft.NET.Native.Runtime.2.2")]
    [InlineData("Microsoft.WindowsAppRuntime.1.5")]
    [InlineData("Microsoft.SecHealthUI")]
    [InlineData("Microsoft.AAD.BrokerPlugin")]
    [InlineData("Microsoft.AccountsControl")]
    [InlineData("windows.immersivecontrolpanel")]
    [InlineData("Microsoft.Windows.ShellExperienceHost")]
    [InlineData("Microsoft.Windows.StartMenuExperienceHost")]
    [InlineData("MicrosoftWindows.Client.CBS")]
    [InlineData("Microsoft.Windows.Photos")]
    [InlineData("Microsoft.WindowsNotepad")]
    [InlineData("Microsoft.Paint")]
    [InlineData("Microsoft.ScreenSketch")]
    [InlineData("Microsoft.HEIFImageExtension")]
    [InlineData("Microsoft.HEVCVideoExtension")]
    [InlineData("Microsoft.VP9VideoExtensions")]
    [InlineData("Microsoft.WebpImageExtension")]
    public void Classify_ReturnsProtected_ForAppxProtectedListExamples(string name)
    {
        var package = new AppxPackageInfo { Name = name };

        _engine.Classify(package);

        Assert.Equal(Classification.Protected, package.Classification);
    }

    [Theory]
    [InlineData(true, null, true)]
    [InlineData(false, "System", true)]
    [InlineData(false, null, true)] // IsFramework = true
    public void Classify_ReturnsProtected_ForAppxStructuralFlags(bool nonRemovable, string? signatureKind, bool isFramework)
    {
        var package = new AppxPackageInfo
        {
            Name = "Some.Random.Package",
            NonRemovable = nonRemovable,
            SignatureKind = signatureKind,
            IsFramework = isFramework
        };

        _engine.Classify(package);

        Assert.Equal(Classification.Protected, package.Classification);
    }

    [Fact]
    public void Classify_ReturnsRemovable_ForOrdinaryAppxPackage()
    {
        var package = new AppxPackageInfo { Name = "SomeVendor.CasualGame" };

        _engine.Classify(package);

        Assert.Equal(Classification.Removable, package.Classification);
    }
}
