namespace CleanSlate.Core.Removal;

public static class CommandLineSplitter
{
    public readonly record struct Parts(string FileName, string Arguments);

    // shortcut: 인용부호 없고 ".exe"도 없는 경로(공백 포함 미인용 경로)는 첫 공백에서 잘못 잘릴 수 있음.
    // 레지스트리 UninstallString은 거의 항상 인용부호 또는 .exe 확장자를 포함하므로 실무에선 드묾.
    public static Parts Split(string command)
    {
        var trimmed = command.Trim();
        if (trimmed.Length == 0)
            return new Parts("", "");

        if (trimmed[0] == '"')
        {
            var closing = trimmed.IndexOf('"', 1);
            if (closing > 0)
            {
                var fileName = trimmed[1..closing];
                var arguments = trimmed[(closing + 1)..].Trim();
                return new Parts(fileName, arguments);
            }
        }

        var exeIndex = trimmed.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
        if (exeIndex > 0)
        {
            var cut = exeIndex + 4;
            var fileName = trimmed[..cut];
            var arguments = trimmed[cut..].Trim();
            return new Parts(fileName, arguments);
        }

        var spaceIndex = trimmed.IndexOf(' ');
        if (spaceIndex < 0)
            return new Parts(trimmed, "");

        return new Parts(trimmed[..spaceIndex], trimmed[(spaceIndex + 1)..].Trim());
    }
}
