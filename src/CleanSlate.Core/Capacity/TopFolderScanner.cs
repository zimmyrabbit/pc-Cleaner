using System.Collections.Concurrent;
using CleanSlate.Core.Models;

namespace CleanSlate.Core.Capacity;

public sealed class TopFolderScanner
{
    // 전체 트리를 한 번만 순회하면서 각 폴더 크기를 누적한다 — 폴더마다 다시 훑으면 같은 파일을 여러 번 읽게 된다.
    public List<FolderSizeEntry> Scan(string root, int maxDepth = 2)
    {
        var entries = new ConcurrentBag<FolderSizeEntry>();
        SizeOf(new DirectoryInfo(root), depth: 0, maxDepth, entries);
        return entries.ToList();
    }

    private static long SizeOf(DirectoryInfo dir, int depth, int maxDepth, ConcurrentBag<FolderSizeEntry> entries)
    {
        long total = 0;
        var subDirs = new List<DirectoryInfo>();

        try
        {
            foreach (var entry in dir.EnumerateFileSystemInfos())
            {
                if (entry is FileInfo file)
                    total += DiskUsage.SizeOnDisk(file);
                else if (entry is DirectoryInfo sub && !sub.Attributes.HasFlag(FileAttributes.ReparsePoint))
                    subDirs.Add(sub);
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }

        if (depth <= 2)
            Parallel.ForEach(subDirs, new ParallelOptions { MaxDegreeOfParallelism = 4 },
                sub => Interlocked.Add(ref total, SizeOf(sub, depth + 1, maxDepth, entries)));
        else
            foreach (var sub in subDirs)
                total += SizeOf(sub, depth + 1, maxDepth, entries);

        if (depth <= maxDepth)
            entries.Add(new FolderSizeEntry { Path = dir.FullName, SizeBytes = total });

        return total;
    }
}
