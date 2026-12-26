using CleanSlate.Core.Models;
using CleanSlate.Core.Removal;
using CleanSlate.UI.Controls;

namespace CleanSlate.UI.Pages;

public sealed class HistoryPage : Page
{
    private readonly ListGrid _grid;

    public HistoryPage() : base("실행 기록", "지금까지 정리하고 제거한 기록입니다. 두 번 누르면 내용이 열립니다.")
    {
        var open = new FlatButton("내용 보기", ButtonKind.Primary);
        open.Click += (_, _) => { if (_grid!.Current<LogFileEntry>() is { } entry) Open(entry); };
        Actions.Controls.Add(open);

        _grid = new ListGrid { EmptyText = "아직 기록이 없습니다." }
            .AddColumn("날짜", 35, 160)
            .AddColumn("파일", 45, 180)
            .AddColumn("크기", 20, 84, ColumnKind.Size);
        _grid.ItemActivated += item => Open((LogFileEntry)item);
        AddRow(_grid, fill: true);
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible)
            _grid.SetItems(new RemovalLogLister().List(), l => [l.Timestamp?.ToString("yyyy-MM-dd HH:mm:ss") ?? "-", l.FileName, l.SizeBytes]);
    }

    private void Open(LogFileEntry entry)
    {
        using var dialog = new DialogForm($"기록 {entry.FileName}");
        var text = new ThemedTextBox
        {
            Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, WordWrap = false, Dock = DockStyle.Fill, BorderStyle = BorderStyle.None,
            Font = Ui.Font(9.5F, family: "Consolas"), Text = File.ReadAllText(entry.FullPath)
        };
        dialog.AddRow(text, fill: true);
        dialog.Finish();
        text.Select(0, 0);
        dialog.ShowDialog(this);
    }
}
