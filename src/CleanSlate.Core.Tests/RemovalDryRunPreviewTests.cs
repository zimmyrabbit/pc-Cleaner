using CleanSlate.Core.Models;
using CleanSlate.Core.Removal;
using CleanSlate.Core.Rules;
using CleanSlate.Core.Scanners;

namespace CleanSlate.Core.Tests;

// 실제 이 PC의 설치 목록 전체를 대상으로 "드라이런"만 돌려본다: Process는 전혀 실행되지 않는다.
public class RemovalDryRunPreviewTests
{
    [Fact]
    public void DryRunOverRealScan_NeverInvokesProcessRunner()
    {
        var rulesPath = Path.Combine(AppContext.BaseDirectory, "Data", "protected-rules.json");
        var engine = ClassificationEngine.LoadFromFile(rulesPath);

        var programs = new RegistryUninstallScanner().Scan();
        foreach (var program in programs)
            engine.Classify(program);

        var runner = new CountingProcessRunner();
        var orchestrator = new RemovalOrchestrator(engine, runner);

        var result = orchestrator.Run(programs, [], new RemovalOptions(DryRun: true));

        Assert.Equal(0, runner.CallCount);
        Assert.Equal(programs.Count, result.ProgramResults.Count);
        // DryRun 중에는 Process가 절대 실행되지 않으므로, 보호 스킵/미리보기 외의 유일한 경우는
        // "제거 명령 자체가 없는" 레지스트리 항목(Failed)뿐이다.
        Assert.All(result.ProgramResults, r => Assert.True(
            r.Outcome is RemovalOutcome.DryRun or RemovalOutcome.SkippedProtected
            || (r.Outcome == RemovalOutcome.Failed && r.Detail == "제거 명령이 없습니다.")));
        Assert.Null(result.BackupCsvPath);
        Assert.True(File.Exists(result.LogPath));
    }

    private sealed class CountingProcessRunner : IProcessRunner
    {
        public int CallCount { get; private set; }

        public int Run(string fileName, string arguments)
        {
            CallCount++;
            return 0;
        }
    }
}
