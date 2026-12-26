using System.Text;
using CleanSlate.Core.Models;

namespace CleanSlate.Core.Export;

public static class CsvExporter
{
    private static readonly string[] Header =
    [
        "Name", "Version", "Publisher", "Classification", "Reason", "UninstallCommand", "InstallLocation"
    ];

    public static void Export(IEnumerable<InstalledProgram> programs, string path)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", Header));

        foreach (var program in programs)
        {
            sb.AppendLine(string.Join(",", new[]
            {
                Escape(program.DisplayName),
                Escape(program.DisplayVersion),
                Escape(program.Publisher),
                Escape(program.Classification.ToString()),
                Escape(program.ClassificationReason),
                Escape(program.UninstallCommandPreview()),
                Escape(program.InstallLocation)
            }));
        }

        File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
    }

    public static void Export(IEnumerable<string> header, IEnumerable<IEnumerable<string?>> rows, string path)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", header.Select(Escape)));

        foreach (var row in rows)
            sb.AppendLine(string.Join(",", row.Select(Escape)));

        File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
    }

    private static string Escape(string? value)
    {
        value ??= "";
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
    }
}
