using CleanSlate.Core.Removal;

namespace CleanSlate.Core.Capacity;

public sealed class LargeFile
{
    public required string Path { get; init; }
    public required long SizeBytes { get; init; }
    public required DateTime LastWriteTime { get; init; }
    public bool IsSelected { get; set; }
}

// 사용자가 직접 만든/받은 파일만 찾는다. 프로그램이 쓰는 폴더(Program Files, ProgramData, AppData)는
// 파일 하나만 지워도 앱이 깨질 수 있어 통째로 제외한다.
public sealed class LargeFileScanner
{
    private static readonly string[] SkippedAtRoot =
        ["Windows", "Windows.old", "Program Files", "Program Files (x86)", "ProgramData", "$Recycle.Bin", "System Volume Information", "Recovery", "Boot", "EFI", "PerfLogs", "MSOCache", "$WinREAgent", "$WINDOWS.~BT", "$Windows.~WS", "Config.Msi"];

    public List<LargeFile> Scan(string root, long minBytes)
    {
        var results = new List<LargeFile>();
        Walk(new DirectoryInfo(root), depth: 0, minBytes, results);
        return results.OrderByDescending(f => f.SizeBytes).ToList();
    }

    private static void Walk(DirectoryInfo dir, int depth, long minBytes, List<LargeFile> results)
    {
        try
        {
            foreach (var entry in dir.EnumerateFileSystemInfos())
            {
                if (entry is DirectoryInfo sub)
                {
                    if (sub.Attributes.HasFlag(FileAttributes.ReparsePoint)
                        || depth == 0 && SkippedAtRoot.Contains(sub.Name, StringComparer.OrdinalIgnoreCase)
                        || sub.Name.Equals("AppData", StringComparison.OrdinalIgnoreCase))
                        continue;

                    Walk(sub, depth + 1, minBytes, results);
                }
                else if (entry is FileInfo file && DiskUsage.SizeOnDisk(file) is var size && size >= minBytes
                    && !file.Attributes.HasFlag(FileAttributes.System)
                    && PathGuard.IsDeletable(file.FullName))
                {
                    results.Add(new LargeFile { Path = file.FullName, SizeBytes = size, LastWriteTime = file.LastWriteTime });
                }
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
