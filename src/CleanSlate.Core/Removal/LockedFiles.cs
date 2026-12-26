using System.Runtime.InteropServices;
using System.Text;

namespace CleanSlate.Core.Removal;

// 사용 중이라 지우지 못한 파일: 누가 쓰는지 알려주고, 다음 부팅 때 지우도록 예약한다.
public static class LockedFiles
{
    private const int MoreData = 234;
    private const uint DelayUntilReboot = 0x4;

    // Windows 설치 프로그램이 "다음 앱을 닫으세요"를 띄울 때 쓰는 기능(Restart Manager)으로 묻는다.
    public static List<string> UsedBy(IEnumerable<string> files)
    {
        // 등록할 파일이 많으면 느려진다.
        var paths = files.Take(2000).ToArray();
        if (paths.Length == 0 || RmStartSession(out var session, 0, new StringBuilder(33)) != 0)
            return [];

        try
        {
            if (RmRegisterResources(session, (uint)paths.Length, paths, 0, IntPtr.Zero, 0, null) != 0)
                return [];

            uint count = 0, reasons = 0;
            var result = RmGetList(session, out var needed, ref count, null, ref reasons);
            if (result != MoreData)
                return [];

            var processes = new ProcessInfo[needed + 8];
            count = (uint)processes.Length;
            if (RmGetList(session, out _, ref count, processes, ref reasons) != 0)
                return [];

            return processes.Take((int)count).Select(p => p.AppName).Where(name => name.Length > 0).Distinct().ToList();
        }
        finally
        {
            RmEndSession(session);
        }
    }

    // 프로그램이 뜨기 전에 지우므로 사용 중일 수 없다. 휴지통을 거치지 않으니 반드시 사용자 확인을 받고 부른다.
    // 하나 예약할 때마다 Windows가 전체 목록을 고쳐 써서, 많으면 큰 파일부터 2,000개만 한다.
    public static List<string> DeleteAtNextBoot(IEnumerable<string> files) => files
        .Where(PathGuard.IsDeletable)
        .Select(path => new FileInfo(path))
        .Where(file => file.Exists)
        .OrderByDescending(file => file.Length)
        .Take(2000)
        .Select(file => file.FullName)
        .Where(path => MoveFileEx(path, null, DelayUntilReboot))
        .ToList();

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ProcessInfo
    {
        public int ProcessId;
        public System.Runtime.InteropServices.ComTypes.FILETIME StartTime;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string AppName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string ServiceName;
        public int ApplicationType;
        public uint AppStatus;
        public uint SessionId;
        [MarshalAs(UnmanagedType.Bool)] public bool Restartable;
    }

    [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)]
    private static extern int RmStartSession(out uint session, int flags, StringBuilder key);

    [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)]
    private static extern int RmRegisterResources(uint session, uint fileCount, string[] files, uint appCount, IntPtr apps, uint serviceCount, string[]? services);

    [DllImport("rstrtmgr.dll")]
    private static extern int RmGetList(uint session, out uint needed, ref uint count, [In, Out] ProcessInfo[]? processes, ref uint rebootReasons);

    [DllImport("rstrtmgr.dll")]
    private static extern int RmEndSession(uint session);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool MoveFileEx(string existing, string? replacement, uint flags);
}
