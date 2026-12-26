using CleanSlate.Core.Capacity;
using CleanSlate.Core.Models;
using CleanSlate.UI.Controls;

namespace CleanSlate.UI.Pages;

public sealed class FoldersPage : Page
{
    private const long SnapshotMinBytes = 100L * 1024 * 1024;

    private readonly ListGrid _grid;
    private readonly TreemapControl _treemap = new() { Dock = DockStyle.Fill, Margin = new Padding(14, 0, 0, 0) };
    private readonly FlatButton _up = new("위로") { Enabled = false };
    private readonly TextLabel _path = new(TextRole.Heading, Drive) { Margin = new Padding(0, 0, 0, 10) };

    private Dictionary<string, long> _sizes = [];
    private ILookup<string, FolderSizeEntry> _children = Array.Empty<FolderSizeEntry>().ToLookup(e => e.Path);
    private Dictionary<string, long> _previous = [];
    private string _current = Drive;

    public FoldersPage() : base("폴더 분석", "C드라이브를 어떤 폴더가 차지하는지 봅니다. 폴더를 두 번 누르면 안으로 들어갑니다.")
    {
        var scan = new FlatButton("검사", ButtonKind.Primary);
        scan.Click += async (_, _) => await ScanAsync();
        var open = new FlatButton("탐색기로 열기");
        open.Click += (_, _) => System.Diagnostics.Process.Start("explorer.exe", $"\"{_grid!.Current<FolderDiff>()?.Path ?? _current}\"");
        _up.Click += (_, _) => { _current = Path.GetDirectoryName(_current) ?? Drive; ShowFolder(); };
        Actions.Controls.AddRange([scan, _up, open]);
        AddRow(_path);

        _grid = new ListGrid { EmptyText = "검사를 누르면 폴더별 용량이 나옵니다." }
            .AddColumn("폴더", 34, 90)
            .AddColumn("크기", 20, 76, ColumnKind.Size)
            .AddColumn("비중", 22, 50, ColumnKind.Share)
            .AddColumn("변화", 24, 80, ColumnKind.Size);
        _grid.ItemActivated += item => OpenFolder((FolderDiff)item);
        _treemap.ItemActivated += OpenFolder;

        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        body.Controls.Add(_grid, 0, 0);
        body.Controls.Add(_treemap, 1, 0);
        AddRow(body, fill: true);
    }

    public Task ScanAsync() => RunAsync("C드라이브 전체 폴더를 재는 중입니다. 몇 분 걸릴 수 있습니다.", async () =>
    {
        await Task.Run(() =>
        {
            var entries = new TopFolderScanner().Scan(Drive, maxDepth: 6);
            var store = new CapacityHistoryStore();
            _previous = (store.LoadLatestBefore(DateTime.Today) ?? []).ToDictionary(e => e.Path, e => e.SizeBytes);
            store.SaveSnapshot(DateTime.Today, entries.Where(e => e.SizeBytes >= SnapshotMinBytes).ToList());

            _sizes = entries.ToDictionary(e => e.Path, e => e.SizeBytes);
            _children = entries.Where(e => e.Path != Drive).ToLookup(e => Path.GetDirectoryName(e.Path)!);
        });
        _current = Drive;
        ShowFolder();
        Status = $"검사한 용량 {Ui.FormatSize(_sizes.GetValueOrDefault(Drive))}. 권한이 없는 폴더는 빠져서 실제 사용량보다 작게 나올 수 있습니다.";
    });

    private void OpenFolder(FolderDiff folder)
    {
        if (IsBusy || !_children[folder.Path].Any())
            return;
        _current = folder.Path;
        ShowFolder();
    }

    private void ShowFolder()
    {
        var total = Math.Max(1, _sizes.GetValueOrDefault(_current));
        var folders = _children[_current]
            .Where(e => e.SizeBytes > 0)
            .OrderByDescending(e => e.SizeBytes)
            .Select(e => new FolderDiff { Path = e.Path, CurrentSizeBytes = e.SizeBytes, PreviousSizeBytes = _previous.TryGetValue(e.Path, out var size) ? size : null })
            .ToList();

        _path.Text = $"{_current}   {Ui.FormatSize(total)}";
        _up.Enabled = _current != Drive;
        _grid.SetItems(folders, f => [Path.GetFileName(f.Path), f.CurrentSizeBytes, (double)f.CurrentSizeBytes / total, f.PreviousSizeBytes is null ? null : f.DeltaBytes]);
        _treemap.SetData(folders.Take(30).ToList());
    }
}
