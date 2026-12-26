using System.Diagnostics;

namespace CleanSlate.Core.Removal;

public sealed record RestorePointResult(bool Success, string Message);

public sealed class RestorePointService
{
    // Windows는 기본적으로 24시간에 한 번만 복원 지점 생성을 허용한다 — 실패해도 예외로 던지지 않고 결과로 알려준다.
    public RestorePointResult TryCreate(string description = "CleanSlate 제거 작업 전")
    {
        var command = $"Checkpoint-Computer -Description '{description}' -RestorePointType 'APPLICATION_UNINSTALL'";

        var psi = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = $"-NoProfile -NonInteractive -Command \"{command.Replace("\"", "\\\"")}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        try
        {
            using var process = Process.Start(psi) ?? throw new InvalidOperationException("powershell.exe를 시작할 수 없습니다.");
            var error = process.StandardError.ReadToEnd();
            process.WaitForExit();

            if (process.ExitCode == 0)
                return new RestorePointResult(true, "복원 지점을 생성했습니다.");

            return new RestorePointResult(false, string.IsNullOrWhiteSpace(error) ? $"복원 지점 생성 실패 (종료 코드 {process.ExitCode})" : error.Trim());
        }
        catch (Exception ex)
        {
            return new RestorePointResult(false, ex.Message);
        }
    }
}
