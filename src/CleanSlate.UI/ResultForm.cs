using CleanSlate.Core.Models;
using CleanSlate.Core.Removal;
using CleanSlate.UI.Controls;

namespace CleanSlate.UI;

public sealed record ResultLine(string Status, string Name, string Detail);

public sealed class ResultForm : DialogForm
{
    public ResultForm(string title, string summary, List<ResultLine> lines, List<LeftoverItem>? leftovers = null) : base(title)
    {
        AddRow(new TextLabel(TextRole.Heading, summary) { Margin = new Padding(0, 0, 0, 12) });

        var grid = new ListGrid { StatusColor = StatusColor, WrapText = true }
            .AddColumn("결과", 14, 104, ColumnKind.Status)
            .AddColumn("이름", 28, 160)
            .AddColumn("내용", 58, 220);
        AddRow(grid, fill: true);

        if (leftovers is { Count: > 0 })
            AddLeftovers(leftovers);

        Finish();
        grid.SetItems(lines, l => [l.Status, l.Name, l.Detail]);
    }

    private static Color StatusColor(string status) => status switch
    {
        "완료" => Ui.Theme.Good,
        "실패" => Ui.Theme.Danger,
        "건너뜀" or "일부 남음" => Ui.Theme.Warning,
        _ => Ui.Theme.TextSecondary
    };

    private void AddLeftovers(List<LeftoverItem> leftovers)
    {
        AddRow(new TextLabel(TextRole.Heading, $"제거 후 남은 폴더 {leftovers.Count}개") { Margin = new Padding(0, 16, 0, 8) });

        var selected = new HashSet<LeftoverItem>();
        var remaining = leftovers.ToList();
        var grid = new ListGrid().AddCheckColumn().AddColumn("프로그램", 30, 140).AddColumn("폴더", 70, 260);
        var move = new FlatButton("선택한 폴더 휴지통으로", ButtonKind.Danger) { Enabled = false, Margin = new Padding(8, 0, 0, 0) };
        grid.CheckedChanged += () => move.Enabled = selected.Count > 0;
        move.Click += (_, _) =>
        {
            var failures = new List<string>();
            foreach (var item in selected.ToList())
            {
                try
                {
                    RecycleBinMover.MoveToRecycleBin(item.Path);
                    remaining.Remove(item);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException) { failures.Add(ex.Message); }
            }
            selected.Clear();
            Fill();
            if (failures.Count > 0)
                MessageBox.Show(this, string.Join("\n", failures), "옮기지 못한 폴더", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        };
        Buttons.Controls.Add(move);
        AddRow(grid, fill: true);
        Fill();

        void Fill()
        {
            grid.SetItems(remaining, l => [l.OwnerDisplayName, l.Path], selected.Contains, (l, v) => { if (v) selected.Add(l); else selected.Remove(l); });
            move.Enabled = selected.Count > 0;
        }
    }
}
