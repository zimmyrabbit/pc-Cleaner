using CleanSlate.Core.Removal;

namespace CleanSlate.Core.Tests;

public class CommandLineSplitterTests
{
    [Fact]
    public void Split_QuotedPathWithArgs()
    {
        var parts = CommandLineSplitter.Split("\"C:\\Program Files\\7-Zip\\Uninstall.exe\" /S");

        Assert.Equal(@"C:\Program Files\7-Zip\Uninstall.exe", parts.FileName);
        Assert.Equal("/S", parts.Arguments);
    }

    [Fact]
    public void Split_Msiexec()
    {
        var parts = CommandLineSplitter.Split("MsiExec.exe /X{65D4A4B9-0000-0000-0000-000000000000}");

        Assert.Equal("MsiExec.exe", parts.FileName);
        Assert.Equal("/X{65D4A4B9-0000-0000-0000-000000000000}", parts.Arguments);
    }

    [Fact]
    public void Split_UnquotedExeWithTrailingArgs()
    {
        var parts = CommandLineSplitter.Split("rundll32.exe C:\\PROGRA~1\\DIFX\\DIFxAppA.dll, DIFxARPUninstallDriverPackage C:\\x.inf");

        Assert.Equal("rundll32.exe", parts.FileName);
        Assert.Equal("C:\\PROGRA~1\\DIFX\\DIFxAppA.dll, DIFxARPUninstallDriverPackage C:\\x.inf", parts.Arguments);
    }

    [Fact]
    public void Split_NoExeNoQuotes_FallsBackToFirstSpace()
    {
        var parts = CommandLineSplitter.Split("msiexec /x {GUID} /qn /norestart");

        Assert.Equal("msiexec", parts.FileName);
        Assert.Equal("/x {GUID} /qn /norestart", parts.Arguments);
    }
}
