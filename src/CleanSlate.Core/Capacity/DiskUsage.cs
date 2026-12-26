using System.Runtime.InteropServices;

namespace CleanSlate.Core.Capacity;

public static class DiskUsage
{
    private const FileAttributes RecallOnDataAccess = (FileAttributes)0x400000;

    internal static readonly EnumerationOptions Recursive = new()
    {
        IgnoreInaccessible = true,
        RecurseSubdirectories = true,
        AttributesToSkip = FileAttributes.ReparsePoint
    };

    // 표시되는 크기와 실제로 차지하는 공간이 다른 파일이 있다. OneDrive "온라인 전용" 파일은 디스크를 차지하지 않고,
    // 스파스 파일(받는 중인 업데이트, 일부 가상 디스크)은 지금까지 쓴 만큼만 차지한다.
    public static long SizeOnDisk(FileInfo file)
    {
        if ((file.Attributes & (RecallOnDataAccess | FileAttributes.Offline)) != 0)
            return 0;
        if (!file.Attributes.HasFlag(FileAttributes.SparseFile))
            return file.Length;

        var low = GetCompressedFileSize(file.FullName, out var high);
        return low == uint.MaxValue && Marshal.GetLastWin32Error() != 0 ? file.Length : (long)high << 32 | low;
    }

    public static long OfDirectory(string path)
    {
        if (!Directory.Exists(path))
            return 0;

        long total = 0;
        try
        {
            foreach (var file in new DirectoryInfo(path).EnumerateFiles("*", Recursive))
                total += SizeOnDisk(file);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return total;
    }

    // 정리한 뒤 남은 파일을 잴 때 쓴다. 그 사이 사라진 파일은 0으로 센다.
    public static long OfFiles(IEnumerable<string> files) =>
        files.Select(f => new FileInfo(f)).Where(f => f.Exists).Sum(SizeOnDisk);

    public static string Format(long bytes)
    {
        const double kb = 1024, mb = kb * 1024, gb = mb * 1024;
        return Math.Abs(bytes) switch
        {
            0 => "0",
            var b when b >= gb => $"{bytes / gb:N1} GB",
            var b when b >= mb => $"{bytes / mb:N0} MB",
            _ => $"{Math.Max(1, Math.Abs(bytes) / kb) * Math.Sign(bytes):N0} KB"
        };
    }

    [DllImport("kernel32.dll", EntryPoint = "GetCompressedFileSizeW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint GetCompressedFileSize(string path, out uint high);
}
