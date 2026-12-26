using CleanSlate.Core.Capacity;
using CleanSlate.Core.Models;
using CleanSlate.Core.Removal;

namespace CleanSlate.Core.Scanners;

public static class ProgramSizer
{
    // 레지스트리에 크기를 적지 않는 프로그램이 많아 설치 폴더를 직접 잰다.
    public static void FillMissingSizes(IReadOnlyCollection<InstalledProgram> programs, IReadOnlyCollection<AppxPackageInfo> packages)
    {
        var options = new ParallelOptions { MaxDegreeOfParallelism = 4 };

        Parallel.ForEach(programs.Where(p => p.EstimatedSizeKb is not > 0 && PathGuard.IsDeletable(p.InstallLocation)), options,
            p => p.EstimatedSizeKb = DiskUsage.OfDirectory(p.InstallLocation!) / 1024);

        Parallel.ForEach(packages.Where(p => !string.IsNullOrWhiteSpace(p.InstallLocation)), options,
            p => p.SizeBytes = DiskUsage.OfDirectory(p.InstallLocation!));
    }
}
