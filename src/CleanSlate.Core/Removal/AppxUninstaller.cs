using CleanSlate.Core.Models;
using CleanSlate.Core.Rules;

namespace CleanSlate.Core.Removal;

public sealed class AppxUninstaller
{
    private readonly IProcessRunner _runner;

    public AppxUninstaller(IProcessRunner? runner = null)
    {
        _runner = runner ?? new ProcessRunner();
    }

    public RemovalResult Execute(AppxPackageInfo package, ClassificationEngine engine, bool dryRun, bool allUsers)
    {
        engine.Classify(package);
        if (package.Classification == Classification.Protected)
            return new RemovalResult
            {
                DisplayName = package.Name,
                Outcome = RemovalOutcome.SkippedProtected,
                Detail = package.ClassificationReason
            };

        if (string.IsNullOrWhiteSpace(package.PackageFullName))
            return new RemovalResult
            {
                DisplayName = package.Name,
                Outcome = RemovalOutcome.Failed,
                Detail = "PackageFullName이 없어 제거할 수 없습니다."
            };

        var allUsersArg = allUsers ? " -AllUsers" : "";
        var command = $"Remove-AppxPackage -Package '{package.PackageFullName}'{allUsersArg}";

        if (dryRun)
            return new RemovalResult
            {
                DisplayName = package.Name,
                Outcome = RemovalOutcome.DryRun,
                Command = command
            };

        var arguments = $"-NoProfile -NonInteractive -Command \"{command.Replace("\"", "\\\"")}\"";
        int exitCode;
        try
        {
            exitCode = _runner.Run("powershell.exe", arguments);
        }
        catch (Exception ex)
        {
            return new RemovalResult
            {
                DisplayName = package.Name,
                Outcome = RemovalOutcome.Failed,
                Command = command,
                Detail = ex.Message
            };
        }

        return new RemovalResult
        {
            DisplayName = package.Name,
            Outcome = exitCode == 0 ? RemovalOutcome.Success : RemovalOutcome.Failed,
            Command = command,
            ExitCode = exitCode
        };
    }
}
