using System.Diagnostics;

namespace CleanSlate.Core.Capacity;

// 업데이트를 다른 PC와 나눠 받는 기능(배달 최적화)이 받아 둔 파일.
// Finished: 다 받은 사본. Unfinished: 받는 중이거나 멈춘 파일로, Windows의 삭제 명령으로도 지워지지 않는다.
public sealed record SharedUpdateCache(long Finished, long Unfinished)
{
    // 폴더를 직접 재면 아직 받지 않은 부분까지 크기로 잡히고, 다 받았는지도 알 수 없어 Windows에 묻는다.
    private const string Query = "Get-DeliveryOptimizationStatus | Where-Object { -not $_.IsPinned } | ForEach-Object { '{0} {1}' -f $_.Status, $_.FileSizeInCache }";

    public static SharedUpdateCache Measure() => Parse(WindowsUpdateAgent.Ask(Read, onError: "", onTimeout: ""));

    // 한 줄에 파일 하나: "Paused 2643542016". 상태는 Downloading, Paused, Complete, Caching.
    public static SharedUpdateCache Parse(string output)
    {
        long finished = 0, unfinished = 0;
        foreach (var line in output.Split('\n', StringSplitOptions.TrimEntries))
        {
            if (line.Split(' ') is not [var status, var size] || !long.TryParse(size, out var bytes))
                continue;
            if (status is "Complete" or "Caching")
                finished += bytes;
            else
                unfinished += bytes;
        }
        return new SharedUpdateCache(finished, unfinished);
    }

    private static string Read()
    {
        var psi = new ProcessStartInfo("powershell.exe", $"-NoProfile -NonInteractive -Command \"{Query}\"") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true };
        using var process = Process.Start(psi) ?? throw new InvalidOperationException("powershell.exe를 시작할 수 없습니다.");
        return process.StandardOutput.ReadToEnd();
    }
}
