using CleanSlate.Core.Capacity;
using CleanSlate.Core.Models;
using CleanSlate.Core.Removal;
using CleanSlate.UI.Controls;

namespace CleanSlate.UI.Pages;

public sealed class FilesPage : Page
{
    private const long Megabyte = 1024 * 1024;

    private readonly ListGrid _grid;
    private readonly FlatButton _delete = new("선택 삭제", ButtonKind.Danger) { Enabled = false };
    private readonly List<(FlatButton Button, long MinBytes)> _filters = [];
    private List<LargeFile> _files = [];
    private long _minBytes = 100 * Megabyte;

    private static readonly string Home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + "\\";
    private readonly ToggleSwitch _homeOnly = new("내 폴더만") { Checked = true };
    private bool _scanned;

    public long? TotalBytes => _scanned ? _files.Where(IsInHome).Sum(f => f.SizeBytes) : null;
    public int Count => _files.Count(IsInHome);

    private static bool IsInHome(LargeFile file) => file.Path.StartsWith(Home, StringComparison.OrdinalIgnoreCase);

    public FilesPage() : base("큰 파일", "내가 만들거나 받은 큰 파일을 찾습니다. Windows와 프로그램이 쓰는 폴더는 검사하지 않습니다.")
    {
        var scan = new FlatButton("검사", ButtonKind.Primary);
        scan.Click += async (_, _) => await ScanAsync();
        var open = new FlatButton("폴더 열기");
        open.Click += (_, _) => { if (_grid!.Current<LargeFile>() is { } file) Reveal(file); };
        _delete.Click += async (_, _) => await DeleteAsync();
        Actions.Controls.AddRange([scan, open, _delete]);

        var filters = Flow();
        foreach (var megabytes in new[] { 10, 100, 500, 1024 })
        {
            var button = new FlatButton(megabytes < 1024 ? $"{megabytes} MB 이상" : "1 GB 이상", ButtonKind.Chip);
            button.Click += (_, _) => { _minBytes = megabytes * Megabyte; ShowFiles(); };
            _filters.Add((button, megabytes * Megabyte));
            filters.Controls.Add(button);
        }
        _homeOnly.CheckedChanged += (_, _) => ShowFiles();
        filters.Controls.Add(_homeOnly);
        AddRow(filters);

        _grid = new ListGrid { EmptyText = "검사를 누르면 큰 파일이 크기순으로 나옵니다." }
            .AddCheckColumn()
            .AddColumn("파일", 32, 150)
            .AddColumn("크기", 9, 76, ColumnKind.Size)
            .AddColumn("수정한 날", 11, 104)
            .AddColumn("위치", 48, 150);
        _grid.CheckedChanged += UpdateButton;
        _grid.ItemActivated += item => Reveal((LargeFile)item);
        AddRow(_grid, fill: true);
        ShowFiles();
    }

    public Task ScanAsync() => RunAsync("큰 파일을 찾는 중입니다.", LoadAsync);

    private async Task LoadAsync()
    {
        _files = await Task.Run(() => new LargeFileScanner().Scan(Drive, 10 * Megabyte));
        _scanned = true;
        ShowFiles();
    }

    private void ShowFiles()
    {
        foreach (var (button, minBytes) in _filters)
            button.Selected = minBytes == _minBytes;

        // 걸러져 안 보이는 파일이 선택된 채 같이 지워지지 않게 한다.
        var visible = _files.Where(f => f.SizeBytes >= _minBytes && (!_homeOnly.Checked || IsInHome(f))).ToList();
        foreach (var file in _files.Except(visible))
            file.IsSelected = false;

        _grid.SetItems(visible, f => [Path.GetFileName(f.Path), f.SizeBytes, f.LastWriteTime.ToString("yyyy-MM-dd"), Path.GetDirectoryName(f.Path)],
            f => f.IsSelected, (f, v) => f.IsSelected = v);
        if (_scanned)
            Status = $"{visible.Count:N0}개, 모두 {Ui.FormatSize(visible.Sum(f => f.SizeBytes))}. 두 번 누르면 파일이 있는 폴더가 열립니다.";
        UpdateButton();
    }

    private void UpdateButton()
    {
        var selected = _files.Where(f => f.IsSelected).ToList();
        _delete.Enabled = selected.Count > 0;
        _delete.Text = selected.Count == 0 ? "선택 삭제" : $"{selected.Count:N0}개 삭제 ({Ui.FormatSize(selected.Sum(f => f.SizeBytes))})";
    }

    private static void Reveal(LargeFile file) => System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{file.Path}\"");

    private async Task DeleteAsync()
    {
        var selected = _files.Where(f => f.IsSelected).ToList();
        var oneDrive = Environment.GetEnvironmentVariable("OneDrive");
        var inCloud = string.IsNullOrEmpty(oneDrive) ? 0 : selected.Count(f => f.Path.StartsWith(oneDrive + "\\", StringComparison.OrdinalIgnoreCase));

        var text = $"파일 {selected.Count:N0}개({Ui.FormatSize(selected.Sum(f => f.SizeBytes))})를 휴지통으로 옮깁니다.\n\n"
            + string.Join("\n", selected.Take(10).Select(f => $"•  {Path.GetFileName(f.Path)}"))
            + (selected.Count > 10 ? $"\n   외 {selected.Count - 10:N0}개" : "");
        if (selected.Count(f => !IsInHome(f)) is > 0 and var outside)
            text += $"\n\n이 중 {outside:N0}개는 내 폴더 밖에 있어 프로그램이 쓰는 파일일 수 있습니다. 확실하지 않으면 빼세요.";
        if (inCloud > 0)
            text += $"\n\n이 중 {inCloud:N0}개는 OneDrive 파일이라, 지우면 다른 기기와 클라우드에서도 사라집니다.";
        if (!Confirm(text + "\n\n계속할까요?", "파일 삭제 확인"))
            return;

        await RunAsync("휴지통으로 옮기는 중입니다.", async () =>
        {
            var before = FreeBytes;
            var results = await Task.Run(() => Delete(selected));
            _files = _files.Where(f => File.Exists(f.Path)).ToList();

            if (CapacityScanner.CreateRecycleBinItem() is { SizeBytes: > 0 } bin
                && Confirm($"휴지통({Ui.FormatSize(bin.SizeBytes)})을 비워야 공간이 생깁니다.\n\n지금 비울까요? 이미 휴지통에 있던 파일까지 모두 사라지고 되돌릴 수 없습니다.", "휴지통 비우기"))
                await Task.Run(() => RecycleBin.Empty(Drive));

            var after = FreeBytes;
            ShowFiles();
            using var dialog = new ResultForm("파일 삭제 결과", $"남은 공간 {Ui.FormatSize(before)} → {Ui.FormatSize(after)}", results);
            dialog.ShowDialog(this);
        });
    }

    private static List<ResultLine> Delete(List<LargeFile> files)
    {
        using var logger = new RemovalLogger();
        return files.Select(file =>
        {
            string? error = null;
            try { RecycleBinMover.MoveToRecycleBin(file.Path); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
            {
                error = LockedFiles.UsedBy([file.Path]) is { Count: > 0 } programs
                    ? $"{string.Join(", ", programs)}에서 쓰고 있습니다. 닫거나 제거한 뒤 다시 지우세요."
                    : ex.Message;
            }

            logger.LogLine($"[파일] {file.Path} -> {error ?? "휴지통으로 이동"}");
            return new ResultLine(error is null ? "완료" : "실패", Path.GetFileName(file.Path), error ?? file.Path);
        }).ToList();
    }
}
