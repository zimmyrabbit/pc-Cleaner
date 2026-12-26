using CleanSlate.Core.Capacity;

namespace CleanSlate.Core.Removal;

// Left: 남긴 파일 전부. InUse: 그중 실제로 잠겨 있어 누가 쓰는지 물어볼 수 있는 파일.
public sealed record CleanResult(long Bytes, List<string> Left, List<string> InUse);

// 폴더째 휴지통으로 보내면 안의 파일이 하나만 사용 중이어도 Windows가 폴더 전체를 남긴다.
// 그래서 지울 수 있는 것만 묶음 폴더 하나에 모아 한 번에 보낸다. 이름만 바꾸는 것이라 파일이 많아도 빠르다.
public static class FolderCleaner
{
    private static readonly DateTime LastBoot = DateTime.Now - TimeSpan.FromMilliseconds(Environment.TickCount64);

    // send: 묶음 폴더를 치우는 방법(휴지통 또는 바로 삭제). 실패하면 모은 파일을 제자리로 돌려놓는다.
    // allowPartial: 사용 중인 하위 폴더에서도 지울 수 있는 파일은 지운다. 아니면 그 폴더를 통째로 남긴다.
    public static CleanResult Clear(string folder, Action<string> send, bool allowPartial, DateTime? lastBoot = null)
    {
        // 단일 exe로 실행 중이면 이 앱의 라이브러리가 %TEMP%\.net에 풀려 있다.
        var entries = new DirectoryInfo(folder).EnumerateFileSystemInfos()
            .Where(e => !e.Name.Equals(".net", StringComparison.OrdinalIgnoreCase) && PathGuard.IsDeletable(e.FullName)).ToList();

        var bundle = Directory.CreateDirectory(Path.Combine(folder, $"CleanSlate-{DateTime.Now:HHmmss}"));
        List<string> left = [], inUse = [];
        try
        {
            foreach (var entry in entries)
                Collect(entry);

            var bytes = DiskUsage.OfDirectory(bundle.FullName);
            if (bundle.EnumerateFiles("*", DiskUsage.Recursive).Any())
                send(bundle.FullName);

            left.RemoveAll(file => !File.Exists(file));
            return new CleanResult(bytes, left, inUse);
        }
        finally
        {
            if (Directory.Exists(bundle.FullName))
                PutBack(bundle, folder);
        }

        void Collect(FileSystemInfo entry)
        {
            List<FileInfo> files;
            try { files = FilesOf(entry); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return; }

            var busy = files.Where(IsInUse).Select(f => f.FullName).ToHashSet();
            inUse.AddRange(busy);
            if (busy.Count == 0 && TryMove(entry, Path.Combine(bundle.FullName, entry.Name)))
                return;

            foreach (var file in files)
            {
                // 사용 중인 폴더에서 이번 부팅 뒤에 생긴 파일은 잠겨 있지 않아도 실행 중인 프로그램의 것일 수 있다.
                var removable = allowPartial && !busy.Contains(file.FullName) && PathGuard.IsDeletable(file.FullName)
                    && file.CreationTime < (lastBoot ?? LastBoot) && file.LastWriteTime < (lastBoot ?? LastBoot);
                if (!removable || !TryMove(file, Path.Combine(bundle.FullName, Path.GetRelativePath(folder, file.FullName))))
                    left.Add(file.FullName);
            }
        }
    }

    public static void DeletePermanently(string path)
    {
        if (!PathGuard.IsDeletable(path))
            throw new InvalidOperationException($"보호된 경로라 삭제하지 않았습니다: {path}");

        DeleteTree(new DirectoryInfo(path));
    }

    // Directory.Delete는 읽기 전용 파일이나 정션이 섞여 있으면 중간에 멈춘다. 정션은 안을 보지 않고 링크만 지운다.
    private static void DeleteTree(FileSystemInfo entry)
    {
        if (entry is DirectoryInfo folder && !folder.Attributes.HasFlag(FileAttributes.ReparsePoint))
            foreach (var child in folder.EnumerateFileSystemInfos())
                DeleteTree(child);

        if (entry.Attributes.HasFlag(FileAttributes.ReadOnly))
            entry.Attributes &= ~FileAttributes.ReadOnly;
        entry.Delete();
    }

    // 정션 안의 파일은 다른 곳에 있는 진짜 파일이라 세지 않는다. 옮길 때도 링크만 옮겨진다.
    private static List<FileInfo> FilesOf(FileSystemInfo entry) => entry switch
    {
        FileInfo file => [file],
        DirectoryInfo folder when !folder.Attributes.HasFlag(FileAttributes.ReparsePoint) => folder.EnumerateFiles("*", DiskUsage.Recursive).ToList(),
        _ => []
    };

    // 실행 중인 exe와 불러온 DLL은 이름도 바뀌고 읽기로도 열린다. 쓰기로 열어 봐야 사용 중인 줄 안다.
    // 읽기를 함께 요청하면 백신이 파일마다 내용을 검사해 열 배 넘게 느려진다.
    private static bool IsInUse(FileInfo file)
    {
        // 읽기 전용 파일은 쓰기로 열리지 않는다. 잠깐 풀었다가 되돌린다.
        var unlocked = file.IsReadOnly && TrySetReadOnly(file, false);
        try
        {
            foreach (var access in new[] { FileAccess.Write, FileAccess.Read })
            {
                try
                {
                    using var _ = file.Open(FileMode.Open, access, FileShare.None);
                    return false;
                }
                catch (UnauthorizedAccessException) { } // 쓰기 권한이 없다. 읽기로 다시 연다.
                catch (IOException) { return true; }
            }
            return true;
        }
        finally
        {
            if (unlocked)
                TrySetReadOnly(file, true);
        }
    }

    private static bool TrySetReadOnly(FileInfo file, bool value)
    {
        try
        {
            file.IsReadOnly = value;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    private static bool TryMove(FileSystemInfo entry, string destination)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            if (entry is DirectoryInfo folder)
                folder.MoveTo(destination);
            else
                ((FileInfo)entry).MoveTo(destination);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    private static void PutBack(DirectoryInfo from, string to)
    {
        foreach (var entry in from.EnumerateFileSystemInfos().ToList())
        {
            var original = Path.Combine(to, entry.Name);
            if (entry is DirectoryInfo folder && Directory.Exists(original))
                PutBack(folder, original);
            else
                TryMove(entry, original);
        }

        if (!from.EnumerateFileSystemInfos().Any())
            from.Delete();
    }
}
