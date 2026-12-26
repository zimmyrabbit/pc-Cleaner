using CleanSlate.Core.Rules;
using CleanSlate.Core.Export;
using CleanSlate.Core.Scanners;

namespace CleanSlate.Core.Tests;

// 실제 이 PC를 스캔해서 분류 결과를 CSV로 떨어뜨린다 (완료조건 #7: 제거 전 사람이 먼저 검토).
public class ScanPreviewTests
{
    [Fact]
    public void ScanAndExport_WritesReviewableCsv()
    {
        var rulesPath = Path.Combine(AppContext.BaseDirectory, "Data", "protected-rules.json");
        var engine = ClassificationEngine.LoadFromFile(rulesPath);

        var programs = new RegistryUninstallScanner().Scan();
        foreach (var program in programs)
            engine.Classify(program);

        var outputPath = Path.Combine(AppContext.BaseDirectory, "scan-preview.csv");
        CsvExporter.Export(programs, outputPath);

        Assert.True(File.Exists(outputPath));
        Assert.NotEmpty(programs);
    }
}
