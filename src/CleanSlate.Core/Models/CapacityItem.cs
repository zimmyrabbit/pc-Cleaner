namespace CleanSlate.Core.Models;

public enum CapacityActionKind
{
    None,
    HibernateOff,
    DismComponentCleanup,
    WindowsUpdateCacheClear,
    DeliveryOptimizationClear,
    ClearFolderContents,
    DeleteFolderContents,
    EmptyRecycleBin
}

public sealed class CapacityItem
{
    public required string Category { get; init; }
    public required string Description { get; init; }
    public string? Path { get; init; }

    // 브라우저 프로필처럼 한 항목이 여러 폴더일 때.
    public IReadOnlyList<string> Folders { get; init; } = [];
    public long SizeBytes { get; init; }
    public required CapacityActionKind ActionKind { get; init; }
    public string? Note { get; init; }
    public bool Recommended { get; init; }

    // 지워도 곧 같은 크기로 다시 차는 항목. 지울 수는 있지만 비는 공간으로 세지 않는다.
    public bool Refills { get; init; }

    // 임시 폴더처럼 파일이 서로 상관없는 곳. 캐시는 일부만 사라지면 깨질 수 있어 사용 중인 하위 폴더를 통째로 남긴다.
    public bool AllowPartial { get; init; }

    // 업데이트를 설치하는 동안 Windows가 쓰는 곳. 도중에 지우면 설치가 깨질 수 있다.
    public bool UsedByWindowsUpdate { get; init; }

    // 휴지통을 거치지 않아 되돌릴 수 없는 항목. 다시 받을 수 있는 설치 파일만 이렇게 지운다.
    public bool IsPermanent => ActionKind is CapacityActionKind.WindowsUpdateCacheClear or CapacityActionKind.DeliveryOptimizationClear or CapacityActionKind.DeleteFolderContents;

    public bool IsSelected { get; set; }

    // WinSxS 폴더 크기는 하드링크 때문에 부풀려져 있고 DISM이 얼마나 줄일지 미리 알 수 없어 예상치에 넣지 않는다.
    public long? ReclaimableBytes => ActionKind switch
    {
        CapacityActionKind.None => 0,
        CapacityActionKind.DismComponentCleanup => null,
        _ => Refills ? 0 : SizeBytes
    };
}
