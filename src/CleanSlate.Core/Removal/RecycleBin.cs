using System.Runtime.InteropServices;

namespace CleanSlate.Core.Removal;

public static class RecycleBin
{
    private const uint NoConfirmationNoUiNoSound = 0x1 | 0x2 | 0x4;

    public static (long SizeBytes, long Count) Query(string driveRoot)
    {
        var info = new QueryInfo { Size = Marshal.SizeOf<QueryInfo>() };
        return SHQueryRecycleBin(driveRoot, ref info) == 0 ? (info.Bytes, info.Items) : (0, 0);
    }

    // 영구 삭제 — 되돌릴 수 없으므로 호출하는 쪽에서 반드시 사용자 확인을 받아야 한다.
    public static void Empty(string driveRoot)
    {
        if (Query(driveRoot).Count == 0)
            return;

        var result = SHEmptyRecycleBin(IntPtr.Zero, driveRoot, NoConfirmationNoUiNoSound);
        if (result != 0)
            Marshal.ThrowExceptionForHR(result);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct QueryInfo
    {
        public int Size;
        public long Bytes;
        public long Items;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHQueryRecycleBin(string rootPath, ref QueryInfo info);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHEmptyRecycleBin(IntPtr hwnd, string rootPath, uint flags);
}
