using CleanSlate.Core.Export;
using CleanSlate.Core.Models;
using CleanSlate.Core.Rules;

namespace CleanSlate.Core.Removal;

public sealed record RemovalOptions(bool DryRun = true, bool AllUsersAppx = false);

public sealed class RemovalProgress
{
    public required int Completed { get; init; }
    public required int Total { get; init; }
    public required string CurrentItem { get; init; }
}

public sealed class RemovalRunResult
{
    public required List<RemovalResult> ProgramResults { get; init; }
    public required List<RemovalResult> AppxResults { get; init; }
    public required List<LeftoverItem> Leftovers { get; init; }
    public required string LogPath { get; init; }
    public string? BackupCsvPath { get; init; }
}

public sealed class RemovalOrchestrator
{
    private readonly ClassificationEngine _engine;
    private readonly UninstallExecutor _executor;
    private readonly AppxUninstaller _appxUninstaller;
    private readonly LeftoverScanner _leftoverScanner;

    public RemovalOrchestrator(ClassificationEngine engine, IProcessRunner? runner = null, LeftoverScanner? leftoverScanner = null)
    {
        _engine = engine;
        _executor = new UninstallExecutor(runner);
        _appxUninstaller = new AppxUninstaller(runner);
        _leftoverScanner = leftoverScanner ?? new LeftoverScanner();
    }

    public RemovalRunResult Run(
        List<InstalledProgram> programs,
        List<AppxPackageInfo> appxPackages,
        RemovalOptions options,
        IProgress<RemovalProgress>? progress = null)
    {
        using var logger = new RemovalLogger();
        logger.LogLine($"제거 시작 - DryRun={options.DryRun}, 프로그램 {programs.Count}개, AppX {appxPackages.Count}개");

        string? backupCsvPath = null;
        if (!options.DryRun && programs.Count > 0)
        {
            backupCsvPath = Path.Combine(Path.GetDirectoryName(logger.LogPath)!, $"backup_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
            CsvExporter.Export(programs, backupCsvPath);
            logger.LogLine($"선택 목록 백업: {backupCsvPath}");
        }

        var programResults = new List<RemovalResult>();
        var appxResults = new List<RemovalResult>();
        var leftovers = new List<LeftoverItem>();

        var total = programs.Count + appxPackages.Count;
        var completed = 0;

        foreach (var program in programs)
        {
            progress?.Report(new RemovalProgress { Completed = completed, Total = total, CurrentItem = program.DisplayName });

            var result = _executor.Execute(program, _engine, options.DryRun);
            programResults.Add(result);
            logger.LogLine($"{program.DisplayName} -> {result.Outcome} ({result.Detail ?? result.Command ?? ""})");

            if (result.Outcome is RemovalOutcome.Success or RemovalOutcome.RebootRequired)
                leftovers.AddRange(_leftoverScanner.Scan(program.DisplayName, program.InstallLocation));

            completed++;
        }

        foreach (var package in appxPackages)
        {
            progress?.Report(new RemovalProgress { Completed = completed, Total = total, CurrentItem = package.Name });

            var result = _appxUninstaller.Execute(package, _engine, options.DryRun, options.AllUsersAppx);
            appxResults.Add(result);
            logger.LogLine($"{package.Name} -> {result.Outcome} ({result.Detail ?? result.Command ?? ""})");

            completed++;
        }

        progress?.Report(new RemovalProgress { Completed = total, Total = total, CurrentItem = "" });

        return new RemovalRunResult
        {
            ProgramResults = programResults,
            AppxResults = appxResults,
            Leftovers = leftovers,
            LogPath = logger.LogPath,
            BackupCsvPath = backupCsvPath
        };
    }
}
