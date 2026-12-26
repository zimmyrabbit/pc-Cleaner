using CleanSlate.Core.Models;
using CleanSlate.Core.Removal;
using CleanSlate.Core.Rules;

namespace CleanSlate.Core.Tests;

public class UninstallExecutorTests
{
    private static readonly string RulesPath = Path.Combine(AppContext.BaseDirectory, "Data", "protected-rules.json");

    private sealed class FakeProcessRunner : IProcessRunner
    {
        public int CallCount { get; private set; }
        public string? LastFileName { get; private set; }
        public string? LastArguments { get; private set; }
        public int ExitCodeToReturn { get; set; } = 0;

        public int Run(string fileName, string arguments)
        {
            CallCount++;
            LastFileName = fileName;
            LastArguments = arguments;
            return ExitCodeToReturn;
        }
    }

    private static InstalledProgram MakeProgram(string displayName, string uninstallString = "\"C:\\App\\Uninstall.exe\" /S")
        => new()
        {
            DisplayName = displayName,
            UninstallString = uninstallString,
            Source = ProgramSource.RegistryHklm64
        };

    [Fact]
    public void Execute_SkipsProtected_WithoutCallingRunner()
    {
        var engine = ClassificationEngine.LoadFromFile(RulesPath);
        var runner = new FakeProcessRunner();
        var executor = new UninstallExecutor(runner);
        var program = MakeProgram("Microsoft Edge WebView2 Runtime");

        var result = executor.Execute(program, engine, dryRun: false);

        Assert.Equal(RemovalOutcome.SkippedProtected, result.Outcome);
        Assert.Equal(0, runner.CallCount);
    }

    [Fact]
    public void Execute_DryRun_DoesNotCallRunner_ReturnsCommandPreview()
    {
        var engine = ClassificationEngine.LoadFromFile(RulesPath);
        var runner = new FakeProcessRunner();
        var executor = new UninstallExecutor(runner);
        var program = MakeProgram("7-Zip 24.09");

        var result = executor.Execute(program, engine, dryRun: true);

        Assert.Equal(RemovalOutcome.DryRun, result.Outcome);
        Assert.Equal(0, runner.CallCount);
        Assert.Equal("\"C:\\App\\Uninstall.exe\" /S", result.Command);
    }

    [Theory]
    [InlineData(0, RemovalOutcome.Success)]
    [InlineData(3010, RemovalOutcome.RebootRequired)]
    [InlineData(1, RemovalOutcome.Failed)]
    public void Execute_RealRun_MapsExitCode(int exitCode, RemovalOutcome expectedOutcome)
    {
        var engine = ClassificationEngine.LoadFromFile(RulesPath);
        var runner = new FakeProcessRunner { ExitCodeToReturn = exitCode };
        var executor = new UninstallExecutor(runner);
        var program = MakeProgram("7-Zip 24.09");

        var result = executor.Execute(program, engine, dryRun: false);

        Assert.Equal(expectedOutcome, result.Outcome);
        Assert.Equal(1, runner.CallCount);
        Assert.Equal(@"C:\App\Uninstall.exe", runner.LastFileName);
        Assert.Equal("/S", runner.LastArguments);
    }
}
