using System.Runtime.InteropServices;

namespace CleanSlate.Core.Removal;

public static class RecycleBinMover
{
    private const uint Delete = 0x3;

    // VisualBasic FileSystem은 사용 중인 파일마다 오류창을 띄우고, 휴지통보다 큰 파일을 말없이 영구 삭제한다.
    // NOERRORUI로 오류창을 막고 WANTNUKEWARNING으로 영구 삭제 전에 Windows가 묻게 한다.
    private const ushort Flags = 0x4 /*SILENT*/ | 0x10 /*NOCONFIRMATION*/ | 0x40 /*ALLOWUNDO*/ | 0x400 /*NOERRORUI*/ | 0x4000 /*WANTNUKEWARNING*/;

    public static void MoveToRecycleBin(string path)
    {
        if (!PathGuard.IsDeletable(path))
            throw new InvalidOperationException($"보호된 경로라 삭제하지 않았습니다: {path}");

        if (!Path.Exists(path))
            return;

        var operation = new FileOperation { Function = Delete, From = Path.GetFullPath(path) + "\0", Flags = Flags };
        var result = SHFileOperation(ref operation);

        if (result != 0 || operation.Aborted || Path.Exists(path))
            throw new IOException($"사용 중이거나 권한이 없어 옮기지 못했습니다: {path}");
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct FileOperation
    {
        public IntPtr Hwnd;
        public uint Function;
        public string From;
        public string? To;
        public ushort Flags;
        [MarshalAs(UnmanagedType.Bool)] public bool Aborted;
        public IntPtr NameMappings;
        public string? ProgressTitle;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHFileOperation(ref FileOperation operation);
}
