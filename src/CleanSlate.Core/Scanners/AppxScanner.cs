using System.Diagnostics;
using System.Text.Json;
using CleanSlate.Core.Models;

namespace CleanSlate.Core.Scanners;

public sealed class AppxScanner
{
    // -AllUsers 조회는 관리자 권한이 필요하다. 비관리자 환경(스캔 미리보기 등)에서는 false로 호출한다.
    public List<AppxPackageInfo> Scan(bool allUsers = false)
    {
        // SignatureKind는 PowerShell 버전에 따라 ConvertTo-Json이 열거형을 숫자로 직렬화하기도 한다 —
        // 분류 로직이 문자열("System")로 비교하므로 여기서 ToString()으로 미리 문자열로 고정한다.
        var allUsersArg = allUsers ? "-AllUsers " : "";
        var command = $"Get-AppxPackage {allUsersArg}| Select-Object Name,PackageFullName,Publisher,NonRemovable,@{{N='SignatureKind';E={{$_.SignatureKind.ToString()}}}},IsFramework,InstallLocation | ConvertTo-Json -Depth 3 -Compress";

        var psi = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = $"-NoProfile -NonInteractive -Command \"{command.Replace("\"", "\\\"")}\"",
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = Process.Start(psi) ?? throw new InvalidOperationException("powershell.exe를 시작할 수 없습니다.");
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();

        return Parse(output);
    }

    private static List<AppxPackageInfo> Parse(string json)
    {
        var results = new List<AppxPackageInfo>();
        if (string.IsNullOrWhiteSpace(json))
            return results;

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        if (root.ValueKind == JsonValueKind.Array)
        {
            foreach (var element in root.EnumerateArray())
                results.Add(ParsePackage(element));
        }
        else if (root.ValueKind == JsonValueKind.Object)
        {
            results.Add(ParsePackage(root));
        }

        return results;
    }

    private static AppxPackageInfo ParsePackage(JsonElement element) => new()
    {
        Name = GetString(element, "Name") ?? "",
        PackageFullName = GetString(element, "PackageFullName"),
        Publisher = GetString(element, "Publisher"),
        NonRemovable = element.TryGetProperty("NonRemovable", out var nonRemovable) && nonRemovable.ValueKind == JsonValueKind.True,
        SignatureKind = GetString(element, "SignatureKind"),
        InstallLocation = GetString(element, "InstallLocation"),
        IsFramework = element.TryGetProperty("IsFramework", out var isFramework) && isFramework.ValueKind == JsonValueKind.True
    };

    // ConvertTo-Json이 예상과 다른 타입(숫자 등)을 내놓아도 스캔 전체가 죽지 않도록 문자열로 안전하게 변환한다.
    private static string? GetString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var value) || value.ValueKind == JsonValueKind.Null)
            return null;

        return value.ValueKind == JsonValueKind.String ? value.GetString() : value.GetRawText();
    }
}
