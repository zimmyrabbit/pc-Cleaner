using CleanSlate.Core.Models;
using CleanSlate.Core.Removal;

namespace CleanSlate.Core.Capacity;

public sealed class CapacityScanner
{
    private static readonly string Home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    private static readonly string Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    private const string Rebuilt = "지워도 필요할 때 다시 만들어집니다.";

    // 휴지통은 항상 마지막 — 앞에서 휴지통으로 옮긴 것까지 비워야 실제 공간이 생긴다.
    public List<CapacityItem> Scan()
    {
        var sources = new List<Func<IEnumerable<CapacityItem>>>
        {
            () => TempFolder(),
            () => WindowsTemp(),
            () => UpdateCache(),
            () => SharedCacheItems(SharedUpdateCache.Measure()),
            () => AdobeUpdates(),
            () => AppUpdaters(),
            () => Folder("앱 오류 기록", Path.Combine(Local, "CrashDumps"), CapacityActionKind.ClearFolderContents, "앱이 비정상 종료될 때 남긴 덤프입니다.", recommended: true, allowPartial: true),
            () => BrowserCache("Chrome 캐시", Path.Combine(Local, "Google", "Chrome", "User Data")),
            () => BrowserCache("Edge 캐시", Path.Combine(Local, "Microsoft", "Edge", "User Data")),
            () => BrowserCache("Whale 캐시", Path.Combine(Local, "Naver", "Naver Whale", "User Data")),
            () => Folder("npm 캐시", Path.Combine(Local, "npm-cache"), CapacityActionKind.ClearFolderContents, Rebuilt),
            () => Folder("Yarn 캐시", Path.Combine(Local, "Yarn", "Cache"), CapacityActionKind.ClearFolderContents, Rebuilt),
            () => Folder("pip 캐시", Path.Combine(Local, "pip", "Cache"), CapacityActionKind.ClearFolderContents, Rebuilt),
            () => Folder("Gradle 캐시", Path.Combine(Home, ".gradle", "caches"), CapacityActionKind.ClearFolderContents, Rebuilt + " 다음 빌드가 느려집니다."),
            () => Folder("NuGet 패키지", Path.Combine(Home, ".nuget", "packages"), CapacityActionKind.ClearFolderContents, Rebuilt + " 다음 빌드가 느려집니다."),
            () => JetBrainsCaches(),
            () => Folder("Android SDK 임시 파일", Path.Combine(Local, "Android", "Sdk", ".temp"), CapacityActionKind.ClearFolderContents, "받다가 만 설치 파일입니다. Android Studio를 닫고 정리하세요.", allowPartial: true),
            () => Folder("Android 에뮬레이터 이미지", Path.Combine(Local, "Android", "Sdk", "system-images"), CapacityActionKind.DeleteFolderContents, "에뮬레이터를 안 쓸 때만 지우세요. 휴지통을 거치지 않고 바로 지우며, 다시 쓰려면 Android Studio에서 받아야 합니다."),
            () => File("최대 절전 모드 파일", @"C:\hiberfil.sys", CapacityActionKind.HibernateOff, "최대 절전 모드와 빠른 시작이 꺼집니다. 되돌리려면 powercfg /h on"),
            () => Folder("Windows 구성요소(WinSxS)", @"C:\Windows\WinSxS", CapacityActionKind.DismComponentCleanup, "Windows 도구(DISM)로 옛 버전만 정리합니다. 몇 분 걸리고, 표시된 크기 전부가 줄지는 않습니다."),
            () => Folder("Windows 새 버전 설치 파일", @"C:\$WINDOWS.~BT", CapacityActionKind.None, "업데이트를 마치면 Windows가 치웁니다. 그 뒤에도 남으면 Windows 설정 > 시스템 > 저장소 > 임시 파일에서 지우세요."),
            () => Folder("이전 Windows", @"C:\Windows.old", CapacityActionKind.None, "Windows 설정 > 시스템 > 저장소 > 임시 파일에서 지우세요."),
            () => File("페이지 파일", @"C:\pagefile.sys", CapacityActionKind.None, "Windows가 메모리로 쓰는 파일이라 지울 수 없습니다."),
            () => VirtualDisks(),
            () => RecycleBinItem()
        };

        return sources.AsParallel().AsOrdered().WithDegreeOfParallelism(4)
            .Select(source => source().Where(i => i.SizeBytes >= 1024 * 1024).ToList())
            .ToList()
            .SelectMany(items => items)
            .ToList();
    }

    // TEMP를 C:\Temp 같은 일반 폴더로 바꿔 쓰는 PC에서는 다른 파일이 섞여 있을 수 있어 추천에서 뺀다.
    private static IEnumerable<CapacityItem> TempFolder()
    {
        var path = Path.TrimEndingDirectorySeparator(Path.GetTempPath());
        var isDefault = path.StartsWith(Path.Combine(Local, "Temp"), StringComparison.OrdinalIgnoreCase);
        return Folder("임시 파일", path, CapacityActionKind.ClearFolderContents,
            isDefault ? "프로그램이 쓰다 남긴 파일입니다. 사용 중인 파일은 건너뜁니다." : "일반 폴더를 임시 폴더로 쓰는 PC입니다. 직접 넣어 둔 파일이 없는지 먼저 확인하세요.", recommended: isDefault, allowPartial: true);
    }

    private static IEnumerable<CapacityItem> WindowsTemp()
    {
        const string path = @"C:\Windows\Temp";
        return Folder("Windows 임시 파일", path, CapacityActionKind.ClearFolderContents,
            RepeatedlyFailingApp(path) is { } app
                ? $"지워도 다시 쌓입니다. Windows가 '{app}' 앱 설치에 되풀이해 실패하면서 그때마다 로그를 남깁니다."
                : "Windows가 쓰다 남긴 파일입니다. 사용 중인 파일은 건너뜁니다.", recommended: true, allowPartial: true, usedByWindowsUpdate: true);
    }

    // 앱 설치가 실패하면 Windows가 보고서와 함께 이벤트 로그 사본 수십 MB를 임시 폴더에 남긴다.
    // 보고서 첫 줄: Package full name = MicrosoftWindows.Client.WebExperience_526.28801.60.0_neutral_~_cw5n1h2txyewy
    public static string? RepeatedlyFailingApp(string tempFolder)
    {
        try
        {
            return new DirectoryInfo(tempFolder).EnumerateFiles("AppxErrorReport_*.txt")
                .Select(report => System.IO.File.ReadLines(report.FullName).FirstOrDefault("").Split('=')[^1].Trim().Split('_')[0])
                .GroupBy(app => app)
                .Where(group => group.Key.Length > 0 && group.Count() >= 3)
                .MaxBy(group => group.Count())?.Key;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    private static IEnumerable<CapacityItem> UpdateCache()
    {
        const string path = @"C:\Windows\SoftwareDistribution\Download";
        return Directory.Exists(path) ? [UpdateCacheItem(path, DiskUsage.OfDirectory(path), WindowsUpdateAgent.DownloadedButNotInstalled())] : [];
    }

    // waiting: 받아 두고 아직 설치하지 않은 업데이트. 확인하지 못했으면 null.
    public static CapacityItem UpdateCacheItem(string path, long sizeBytes, IReadOnlyCollection<string>? waiting) => new()
    {
        Category = "Windows 업데이트 캐시",
        Description = path,
        Path = path,
        SizeBytes = sizeBytes,
        ActionKind = CapacityActionKind.WindowsUpdateCacheClear,
        Note = waiting switch
        {
            null => "설치를 기다리는 업데이트가 있는지 확인하지 못했습니다. 있으면 지워도 Windows가 다시 받습니다.",
            { Count: 0 } => "이미 설치한 업데이트 파일입니다. 휴지통을 거치지 않고 바로 지웁니다.",
            _ => $"지워도 Windows가 다시 받습니다. 설치를 기다리는 업데이트: {string.Join(", ", waiting)}. 업데이트를 마친 뒤 정리하세요."
        },
        Recommended = waiting is { Count: 0 },
        Refills = waiting is { Count: > 0 },
        AllowPartial = true,
        UsedByWindowsUpdate = true
    };

    // 받다가 멈춘 파일까지 지울 수 있다고 보여 주면, 지웠다고 나오는데도 목록에 계속 남는다.
    public static IEnumerable<CapacityItem> SharedCacheItems(SharedUpdateCache cache)
    {
        const string path = @"C:\Windows\ServiceProfiles\NetworkService\AppData\Local\Microsoft\Windows\DeliveryOptimization\Cache";
        return
        [
            new CapacityItem
            {
                Category = "업데이트 공유 캐시", Description = path, Path = path, SizeBytes = cache.Finished, ActionKind = CapacityActionKind.DeliveryOptimizationClear,
                Note = "다른 PC에 나눠 주려고 남겨 둔 업데이트 사본입니다. 휴지통을 거치지 않고 바로 지웁니다.", Recommended = true, UsedByWindowsUpdate = true
            },
            new CapacityItem
            {
                Category = "받다가 멈춘 업데이트", Description = path, Path = path, SizeBytes = cache.Unfinished, ActionKind = CapacityActionKind.None,
                Note = "Windows, Office, Edge가 받는 중이거나 받다가 멈춘 파일이라 지울 수 없습니다. 이어받지 않으면 며칠 뒤 Windows가 지웁니다."
            }
        ];
    }

    // ARM 폴더에는 설정도 들어 있어서 버전별 다운로드 폴더만 대상으로 한다.
    private static IEnumerable<CapacityItem> AdobeUpdates()
    {
        var roots = new[] { Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), Local }
            .Select(root => Path.Combine(root, "Adobe", "ARM")).Where(Directory.Exists).ToList();
        if (roots.Count == 0)
            return [];

        var downloads = roots.SelectMany(Directory.EnumerateDirectories)
            .Where(d => Path.GetFileName(d) is var name && (name.StartsWith("Acrobat_", StringComparison.OrdinalIgnoreCase) || name.StartsWith("Reader_", StringComparison.OrdinalIgnoreCase)));
        return Folders("Adobe 업데이트 파일", roots[0], downloads, "Acrobat이 받아 두고 치우지 않은 설치 파일입니다. 휴지통을 거치지 않고 바로 지웁니다.", recommended: true, CapacityActionKind.DeleteFolderContents);
    }

    // Electron으로 만든 앱은 업데이트 설치 파일을 %LOCALAPPDATA%\<앱>-updater에 남긴다.
    private static IEnumerable<CapacityItem> AppUpdaters()
    {
        var folders = Directory.EnumerateDirectories(Local, "*-updater")
            .Where(d => System.IO.File.Exists(Path.Combine(d, "installer.exe")) || Directory.Exists(Path.Combine(d, "pending")));
        return Folders("앱 업데이트 파일", Local, folders, "앱이 스스로 업데이트하려고 받은 설치 파일입니다. 휴지통을 거치지 않고 바로 지웁니다.", recommended: true, CapacityActionKind.DeleteFolderContents);
    }

    public static CapacityItem CreateRecycleBinItem()
    {
        var (size, count) = RecycleBin.Query(@"C:\");
        return new CapacityItem
        {
            Category = "휴지통",
            Description = $"C드라이브 휴지통, {count:N0}개",
            Path = @"C:\",
            SizeBytes = size,
            ActionKind = CapacityActionKind.EmptyRecycleBin,
            Note = "비워야 실제로 공간이 생깁니다. 비우면 되돌릴 수 없습니다."
        };
    }

    private static IEnumerable<CapacityItem> RecycleBinItem() => [CreateRecycleBinItem()];

    private static IEnumerable<CapacityItem> VirtualDisks()
    {
        var paths = new List<string>
        {
            Path.Combine(Local, "Docker", "wsl", "data", "ext4.vhdx"),
            Path.Combine(Local, "Docker", "wsl", "disk", "docker_data.vhdx")
        };

        // WSL 배포판 디스크는 항상 Packages\<배포판>\LocalState\ext4.vhdx에 있다.
        var packages = Path.Combine(Local, "Packages");
        if (Directory.Exists(packages))
            paths.AddRange(Directory.EnumerateDirectories(packages).Select(p => Path.Combine(p, "LocalState", "ext4.vhdx")));

        return paths.SelectMany(p => File(p.Contains("Docker") ? "Docker 가상 디스크" : "WSL 가상 디스크", p, CapacityActionKind.None,
            "직접 지우면 안의 데이터가 모두 사라집니다. Docker Desktop이나 WSL에서 정리하세요."));
    }

    private static IEnumerable<CapacityItem> BrowserCache(string category, string userData)
    {
        if (!Directory.Exists(userData))
            return [];

        var caches = Directory.EnumerateDirectories(userData)
            .Where(profile => Path.GetFileName(profile) is var name && (name == "Default" || name.StartsWith("Profile ", StringComparison.Ordinal)))
            .SelectMany(profile => new[] { Path.Combine(profile, "Cache"), Path.Combine(profile, "Code Cache") });
        return Folders(category, userData, caches, "로그인·즐겨찾기는 그대로입니다. 브라우저를 닫고 정리하세요.", recommended: true);
    }

    // %LOCALAPPDATA%\JetBrains에는 Toolbox로 설치한 IDE 본체와 로컬 기록도 있어서 버전별 caches 폴더만 대상으로 한다.
    private static IEnumerable<CapacityItem> JetBrainsCaches()
    {
        var root = Path.Combine(Local, "JetBrains");
        if (!Directory.Exists(root))
            return [];

        return Folders("JetBrains 캐시", root, Directory.EnumerateDirectories(root).Select(ide => Path.Combine(ide, "caches")), Rebuilt + " 다음 실행 때 색인을 다시 만듭니다.");
    }

    private static IEnumerable<CapacityItem> Folders(string category, string root, IEnumerable<string> paths, string note, bool recommended = false, CapacityActionKind action = CapacityActionKind.ClearFolderContents)
    {
        var folders = paths.Where(Directory.Exists).ToList();
        return
        [
            new CapacityItem
            {
                Category = category, Description = root, Path = root, Folders = folders, SizeBytes = folders.Sum(DiskUsage.OfDirectory),
                ActionKind = action, Note = note, Recommended = recommended
            }
        ];
    }

    private static IEnumerable<CapacityItem> File(string category, string path, CapacityActionKind action, string note)
    {
        long size;
        try
        {
            var info = new FileInfo(path);
            if (!info.Exists)
                return [];
            size = DiskUsage.SizeOnDisk(info);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return []; }

        return [new CapacityItem { Category = category, Description = path, Path = path, SizeBytes = size, ActionKind = action, Note = note }];
    }

    private static IEnumerable<CapacityItem> Folder(string category, string path, CapacityActionKind action, string note, bool recommended = false, bool allowPartial = false, bool usedByWindowsUpdate = false)
    {
        if (!Directory.Exists(path))
            return [];

        return
        [
            new CapacityItem
            {
                Category = category, Description = path, Path = path, SizeBytes = DiskUsage.OfDirectory(path), ActionKind = action, Note = note,
                Recommended = recommended, AllowPartial = allowPartial, UsedByWindowsUpdate = usedByWindowsUpdate
            }
        ];
    }
}
