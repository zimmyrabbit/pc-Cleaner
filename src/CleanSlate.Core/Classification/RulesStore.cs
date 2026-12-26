namespace CleanSlate.Core.Rules;

// 기본 규칙은 exe 안에 들어 있고, 사용자가 고친 규칙만 파일로 저장한다 — exe 하나만 복사해도 동작한다.
public static class RulesStore
{
    public static readonly string UserFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CleanSlate", "protected-rules.json");

    public static string LoadText() => File.Exists(UserFilePath) ? File.ReadAllText(UserFilePath) : DefaultText();

    public static string DefaultText()
    {
        using var stream = typeof(RulesStore).Assembly.GetManifestResourceStream("protected-rules.json")!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    public static void Save(string json)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(UserFilePath)!);
        File.WriteAllText(UserFilePath, json);
    }
}
