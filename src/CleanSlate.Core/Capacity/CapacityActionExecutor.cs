using CleanSlate.Core.Models;
using CleanSlate.Core.Removal;

namespace CleanSlate.Core.Capacity;

public sealed class CapacityActionExecutor(IProcessRunner runner, Func<bool>? updateIsInstalling = null, Action<string>? recycle = null, Func<long>? sharedCacheBytes = null)
{
    // 업데이트를 받는 중이면 서비스가 좀처럼 멈추지 않는다. 끝없이 기다리지 않고 45초 뒤 포기한다.
    private const string StopUpdateService =
        "$s = Get-Service wuauserv; if ($s.Status -ne 'Stopped') { $s.Stop(); $s.WaitForStatus('Stopped', '00:00:45') }";

    private readonly Func<bool> _updateIsInstalling = updateIsInstalling ?? WindowsUpdateAgent.IsInstalling;
    private readonly Action<string> _recycle = recycle ?? RecycleBinMover.MoveToRecycleBin;
    private readonly Func<long> _sharedCacheBytes = sharedCacheBytes ?? (() => SharedUpdateCache.Measure().Finished);

    public CapacityActionResult Execute(CapacityItem item)
    {
        try
        {
            if (item.UsedByWindowsUpdate && _updateIsInstalling())
                return new CapacityActionResult(false, "Windows 업데이트가 작업 중이라 건드리지 않았습니다. 끝난 뒤 다시 정리하세요.") { Skipped = true };

            return item.ActionKind switch
            {
                CapacityActionKind.None =>
                    new CapacityActionResult(false, "이 항목에는 실행할 정리 작업이 없습니다."),

                CapacityActionKind.HibernateOff =>
                    MapExitCode(runner.Run("powercfg.exe", "/h off"), "최대 절전 모드를 껐습니다."),

                CapacityActionKind.DismComponentCleanup =>
                    MapExitCode(runner.Run("Dism.exe", "/Online /Cleanup-Image /StartComponentCleanup /NoRestart"), "구성요소 정리를 완료했습니다."),

                CapacityActionKind.WindowsUpdateCacheClear =>
                    ClearUpdateCache(item),

                CapacityActionKind.DeliveryOptimizationClear =>
                    ClearSharedCache(),

                CapacityActionKind.ClearFolderContents =>
                    ClearFolders(item, _recycle, "휴지통으로 옮겼습니다."),

                CapacityActionKind.DeleteFolderContents =>
                    ClearFolders(item, FolderCleaner.DeletePermanently, "지웠습니다."),

                CapacityActionKind.EmptyRecycleBin =>
                    EmptyRecycleBin(item),

                _ => new CapacityActionResult(false, "알 수 없는 작업입니다.")
            };
        }
        catch (Exception ex)
        {
            return new CapacityActionResult(false, ex.Message);
        }
    }

    // 이 명령은 하나도 지우지 못해도 성공으로 끝난다. 줄어든 만큼만 지웠다고 알린다.
    private CapacityActionResult ClearSharedCache()
    {
        var before = _sharedCacheBytes();
        var exitCode = RunPowerShell("Delete-DeliveryOptimizationCache -Force");
        if (exitCode != 0)
            return MapExitCode(exitCode, "");

        var freed = before - _sharedCacheBytes();
        return freed > 0
            ? new CapacityActionResult(true, $"{DiskUsage.Format(freed)}를 지웠습니다.")
            : new CapacityActionResult(false, "Windows가 쓰는 중이라 지우지 못했습니다. 며칠 뒤 Windows가 스스로 지웁니다.");
    }

    private CapacityActionResult ClearUpdateCache(CapacityItem item)
    {
        try
        {
            return RunPowerShell(StopUpdateService) == 0
                ? ClearFolders(item, FolderCleaner.DeletePermanently, "지웠습니다.")
                : new CapacityActionResult(false, "Windows 업데이트가 작업 중이라 멈추지 못해 지우지 않았습니다. PC를 다시 시작한 뒤 해 보세요.");
        }
        finally
        {
            RunPowerShell("Start-Service wuauserv");
        }
    }

    private static CapacityActionResult ClearFolders(CapacityItem item, Action<string> send, string done)
    {
        var folders = (item.Folders.Count > 0 ? item.Folders : [item.Path ?? ""]).Where(Directory.Exists).ToList();
        if (folders.Count == 0)
            return new CapacityActionResult(false, "경로가 없습니다.");

        var results = new List<CleanResult>();
        var errors = new List<string>();
        foreach (var folder in folders)
        {
            // 폴더 하나가 실패해도 나머지는 정리한다.
            try { results.Add(FolderCleaner.Clear(folder, send, item.AllowPartial)); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException) { errors.Add(ex.Message); }
        }

        var bytes = results.Sum(r => r.Bytes);
        var left = results.SelectMany(r => r.Left).ToList();
        var message = new List<string>();
        if (bytes > 0)
            message.Add($"{DiskUsage.Format(bytes)}를 {done}");
        if (left.Count > 0)
            message.Add($"사용 중인 파일 {left.Count:N0}개({DiskUsage.Format(DiskUsage.OfFiles(left))})는 남겼습니다.");
        if (LockedFiles.UsedBy(results.SelectMany(r => r.InUse)) is { Count: > 0 } programs)
            message.Add($"쓰는 프로그램: {string.Join(", ", programs)}. 닫고 다시 정리하면 지워집니다.");
        if (errors.Count > 0)
            message.Add($"폴더 {errors.Count:N0}개는 지우지 못했습니다: {errors[0]}");

        return new CapacityActionResult(errors.Count == 0, message.Count > 0 ? string.Join(" ", message) : "지울 파일이 없습니다.") { Left = left };
    }

    private static CapacityActionResult EmptyRecycleBin(CapacityItem item)
    {
        if (string.IsNullOrWhiteSpace(item.Path))
            return new CapacityActionResult(false, "경로가 없습니다.");

        RecycleBin.Empty(item.Path);
        return new CapacityActionResult(true, "휴지통을 비웠습니다.");
    }

    private int RunPowerShell(string command) =>
        runner.Run("powershell.exe", $"-NoProfile -NonInteractive -Command \"$ErrorActionPreference = 'Stop'; {command}\"");

    private static CapacityActionResult MapExitCode(int exitCode, string successMessage) => exitCode == 0
        ? new CapacityActionResult(true, successMessage)
        : new CapacityActionResult(false, $"작업이 실패했습니다 (종료 코드 {exitCode}).");
}
