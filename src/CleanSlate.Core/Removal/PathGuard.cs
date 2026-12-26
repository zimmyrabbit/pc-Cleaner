namespace CleanSlate.Core.Removal;

// 모든 파일 삭제가 거치는 마지막 방어선. 시스템 폴더, 사용자 폴더 자체, 또는 그 상위 폴더는 어떤 경로로 요청돼도 막는다.
public static class PathGuard
{
    private static readonly string[] SystemTrees =
    [
        Folder(Environment.SpecialFolder.Windows),
        @"C:\System Volume Information",
        @"C:\Recovery",
        @"C:\Boot",
        @"C:\EFI",
        @"C:\$Recycle.Bin",
        // 설치가 끝나지 않은 Windows 새 버전. 일부만 지우면 업데이트가 깨진다.
        @"C:\$WINDOWS.~BT",
        @"C:\$Windows.~WS",
        @"C:\$WinREAgent",
        @"C:\Config.Msi",
        Path.Combine(Folder(Environment.SpecialFolder.CommonApplicationData), "Microsoft"),
        Path.Combine(Folder(Environment.SpecialFolder.ProgramFiles), "WindowsApps")
    ];

    // Windows 폴더 안에서 내용물 삭제를 허용하는 예외.
    private static readonly string[] AllowedInsideSystem =
    [
        Path.Combine(Folder(Environment.SpecialFolder.Windows), "Temp"),
        Path.Combine(Folder(Environment.SpecialFolder.Windows), "SoftwareDistribution", "Download")
    ];

    private static readonly string[] KeepFolders = new[]
    {
        Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86,
        Environment.SpecialFolder.CommonProgramFiles, Environment.SpecialFolder.CommonProgramFilesX86,
        Environment.SpecialFolder.CommonApplicationData, Environment.SpecialFolder.UserProfile,
        Environment.SpecialFolder.ApplicationData, Environment.SpecialFolder.LocalApplicationData,
        Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.MyDocuments,
        Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyVideos, Environment.SpecialFolder.MyMusic
    }.Select(Folder)
     .Append(Path.Combine(Folder(Environment.SpecialFolder.UserProfile), "Downloads"))
     .Append(Path.Combine(Folder(Environment.SpecialFolder.LocalApplicationData), "Microsoft"))
     .Append(Path.Combine(Folder(Environment.SpecialFolder.ApplicationData), "Microsoft"))
     .Append(Path.Combine(Folder(Environment.SpecialFolder.LocalApplicationData), "Packages"))
     .Append(Path.TrimEndingDirectorySeparator(Path.GetTempPath()))
     .Where(p => p.Length > 0)
     .ToArray();

    private static readonly string[] SystemFiles = ["pagefile.sys", "swapfile.sys", "hiberfil.sys", "bootmgr", "bootnxt"];

    // 사용자 설정이 통째로 든 레지스트리 파일. 숨김 속성만 있어 큰 파일 목록에 섞여 나온다.
    private static readonly string[] RegistryHives = ["ntuser.", "usrclass.dat"];

    public static bool IsDeletable(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path))
            return false;

        string full;
        try { full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path)); }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException) { return false; }

        if (string.Equals(full, Path.TrimEndingDirectorySeparator(Path.GetPathRoot(full)!), StringComparison.OrdinalIgnoreCase))
            return false;

        if (Path.GetPathRoot(full) == Path.GetDirectoryName(full) && SystemFiles.Contains(Path.GetFileName(full), StringComparer.OrdinalIgnoreCase))
            return false;

        if (RegistryHives.Any(hive => Path.GetFileName(full).StartsWith(hive, StringComparison.OrdinalIgnoreCase)))
            return false;

        if (KeepFolders.Any(keep => IsSameOrInside(keep, full)))
            return false;

        if (AllowedInsideSystem.Any(allowed => IsSameOrInside(full, allowed) && !IsSameOrInside(allowed, full)))
            return true;

        return !SystemTrees.Any(tree => IsSameOrInside(full, tree) || IsSameOrInside(tree, full));
    }

    private static bool IsSameOrInside(string path, string parent) =>
        path.Equals(parent, StringComparison.OrdinalIgnoreCase)
        || path.StartsWith(Path.TrimEndingDirectorySeparator(parent) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    private static string Folder(Environment.SpecialFolder folder) => Environment.GetFolderPath(folder);
}
