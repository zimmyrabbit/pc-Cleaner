using System.Diagnostics;

namespace CleanSlate.Core.Removal;

// 사일런트 플래그를 추측하지 않는다 — 창이 뜨면 사용자가 처리할 때까지 그대로 대기한다.
// Windows 기본 도구(DISM, PowerShell)는 빈 검은 창만 뜨고 그 창을 닫으면 작업이 도중에 끊기므로, 정리할 때는 창을 숨긴다.
public sealed class ProcessRunner(bool hideWindow = false) : IProcessRunner
{
    public int Run(string fileName, string arguments)
    {
        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            UseShellExecute = false,
            CreateNoWindow = hideWindow
        };

        using var process = Process.Start(psi) ?? throw new InvalidOperationException($"프로세스를 시작할 수 없습니다: {fileName}");
        process.WaitForExit();
        return process.ExitCode;
    }
}
