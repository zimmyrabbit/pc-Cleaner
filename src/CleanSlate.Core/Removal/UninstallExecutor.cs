using CleanSlate.Core.Models;
using CleanSlate.Core.Rules;

namespace CleanSlate.Core.Removal;

public sealed class UninstallExecutor
{
    private readonly IProcessRunner _runner;

    public UninstallExecutor(IProcessRunner? runner = null)
    {
        _runner = runner ?? new ProcessRunner();
    }

    public RemovalResult Execute(InstalledProgram program, ClassificationEngine engine, bool dryRun)
    {
        // 실행 직전 재분류: UI 버그로 보호 항목이 넘어와도 여기서 막는다.
        engine.Classify(program);
        if (program.Classification == Classification.Protected)
            return new RemovalResult
            {
                DisplayName = program.DisplayName,
                Outcome = RemovalOutcome.SkippedProtected,
                Detail = program.ClassificationReason
            };

        var command = program.UninstallCommandPreview();
        if (string.IsNullOrWhiteSpace(command))
            return new RemovalResult
            {
                DisplayName = program.DisplayName,
                Outcome = RemovalOutcome.Failed,
                Detail = "제거 명령이 없습니다."
            };

        if (dryRun)
            return new RemovalResult
            {
                DisplayName = program.DisplayName,
                Outcome = RemovalOutcome.DryRun,
                Command = command
            };

        var parts = CommandLineSplitter.Split(command);
        int exitCode;
        try
        {
            exitCode = _runner.Run(parts.FileName, parts.Arguments);
        }
        catch (Exception ex)
        {
            return new RemovalResult
            {
                DisplayName = program.DisplayName,
                Outcome = RemovalOutcome.Failed,
                Command = command,
                Detail = ex.Message
            };
        }

        var outcome = exitCode switch
        {
            0 => RemovalOutcome.Success,
            3010 => RemovalOutcome.RebootRequired,
            _ => RemovalOutcome.Failed
        };

        return new RemovalResult
        {
            DisplayName = program.DisplayName,
            Outcome = outcome,
            Command = command,
            ExitCode = exitCode
        };
    }
}
