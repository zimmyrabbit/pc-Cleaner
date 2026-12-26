using CleanSlate.Core.Capacity;
using CleanSlate.Core.Models;
using CleanSlate.Core.Removal;
using CleanSlate.UI.Controls;

namespace CleanSlate.UI.Pages;

public sealed class CleanupPage : Page
{
    private readonly ListGrid _grid;
    private readonly FlatButton _clean = new("선택 정리", ButtonKind.Danger) { Enabled = false };
    private List<CapacityItem> _items = [];

    public long? ReclaimableBytes { get; private set; }
    public long? RecycleBinBytes { get; private set; }

    public CleanupPage() : base("캐시·임시 파일", "지워도 다시 만들어지거나 다시 받을 수 있는 파일을 찾습니다. 업데이트 설치 파일은 바로 지우고, 나머지는 휴지통으로 옮깁니다. 휴지통은 비워야 공간이 생깁니다.")
    {
        var scan = new FlatButton("검사", ButtonKind.Primary);
        scan.Click += async (_, _) => await ScanAsync();
        var recommend = new FlatButton("추천 항목 선택");
        recommend.Click += (_, _) => _grid!.CheckWhere<CapacityItem>(i => i.Recommended);
        _clean.Click += async (_, _) => await CleanAsync();
        Actions.Controls.AddRange([scan, recommend, _clean]);

        _grid = new ListGrid { EmptyText = "검사를 누르면 정리할 수 있는 항목이 나옵니다.", WrapText = true }
            .AddCheckColumn()
            .AddColumn("항목", 20, 130)
            .AddColumn("크기", 9, 76, ColumnKind.Size)
            .AddColumn("설명", 50, 170)
            .AddColumn("위치", 21, 100, ColumnKind.Path);
        _grid.CheckedChanged += UpdateButton;
        AddRow(_grid, fill: true);
    }

    public Task ScanAsync() => RunAsync("캐시와 임시 파일을 재는 중입니다.", LoadAsync);

    private async Task LoadAsync()
    {
        _items = await Task.Run(() => new CapacityScanner().Scan());
        ShowItems();
    }

    private void ShowItems()
    {
        ReclaimableBytes = _items.Where(i => i.ActionKind != CapacityActionKind.EmptyRecycleBin).Sum(i => i.ReclaimableBytes ?? 0);
        RecycleBinBytes = _items.Where(i => i.ActionKind == CapacityActionKind.EmptyRecycleBin).Sum(i => i.SizeBytes);

        _grid.SetItems(_items, i => [i.Category, i.SizeBytes, i.Note, i.Description],
            i => i.IsSelected, (i, v) => i.IsSelected = v, i => i.ActionKind != CapacityActionKind.None);
        Status = $"정리할 수 있는 용량 약 {Ui.FormatSize(ReclaimableBytes.Value)}, 휴지통 {Ui.FormatSize(RecycleBinBytes.Value)}. WinSxS는 줄어들 양을 미리 알 수 없어 뺐습니다.";
        UpdateButton();
    }

    private void UpdateButton()
    {
        var selected = _items.Where(i => i.IsSelected).ToList();
        _clean.Enabled = selected.Count > 0;
        _clean.Text = selected.Count == 0 ? "선택 정리" : $"{selected.Count}개 정리 ({Ui.FormatSize(selected.Sum(i => i.ReclaimableBytes ?? 0))})";
    }

    private async Task CleanAsync()
    {
        var selected = _items.Where(i => i.IsSelected).ToList();
        var emptiesBin = selected.Any(i => i.ActionKind == CapacityActionKind.EmptyRecycleBin);
        var text = "다음을 정리합니다.\n\n" + string.Join("\n", selected.Select(i =>
            $"•  {i.Category}  ({Ui.FormatSize(i.SizeBytes)}{(i.IsPermanent ? ", 휴지통 없이 바로 삭제" : "")}{(i.Refills ? ", Windows가 다시 받음" : "")})"));
        if (emptiesBin)
            text += "\n\n휴지통까지 비우므로, 이번에 옮기는 파일과 이미 휴지통에 있던 파일을 되살릴 수 없습니다.";
        if (!Confirm(text + "\n\n계속할까요?", "정리 확인"))
            return;

        await RunAsync("정리하는 중입니다. 항목에 따라 몇 분 걸립니다.", async () =>
        {
            var before = FreeBytes;
            var alreadyInBin = CapacityScanner.CreateRecycleBinItem().SizeBytes;
            var (results, left) = await Task.Run(() => Execute(selected));

            if (!emptiesBin && CapacityScanner.CreateRecycleBinItem() is var bin && bin.SizeBytes > alreadyInBin
                && Confirm($"파일을 휴지통으로 옮겼습니다. 휴지통({Ui.FormatSize(bin.SizeBytes)})을 비워야 공간이 생깁니다.\n\n"
                    + (alreadyInBin > 0 ? $"지금 비울까요? 전부터 있던 {Ui.FormatSize(alreadyInBin)}도 함께 사라지고, 되돌릴 수 없습니다." : "지금 비울까요? 비우면 되돌릴 수 없습니다."), "휴지통 비우기"))
                results.AddRange((await Task.Run(() => Execute([bin]))).Lines);

            if (DiskUsage.OfFiles(left) is >= 1024 * 1024 and var leftBytes
                && Confirm($"실행 중인 프로그램이 쓰고 있어 남은 파일이 {left.Count:N0}개({Ui.FormatSize(leftBytes)}) 있습니다.\n\n"
                    + "PC를 다시 시작할 때 지우도록 예약할까요? 예약한 파일은 휴지통을 거치지 않아 되돌릴 수 없습니다.", "남은 파일 지우기"))
                results.Add(await Task.Run(() => DeleteAtNextBoot(left)));

            var after = FreeBytes;
            await LoadAsync();
            Status = $"정리를 마쳤습니다. 남은 공간 {Ui.FormatSize(before)} → {Ui.FormatSize(after)}";
            using var dialog = new ResultForm("정리 결과", $"남은 공간 {Ui.FormatSize(before)} → {Ui.FormatSize(after)}", results);
            dialog.ShowDialog(this);
        });
    }

    // Left: 재부팅할 때 지워도 되는 파일. 캐시는 일부만 사라지면 깨질 수 있어 넣지 않는다.
    private static (List<ResultLine> Lines, List<string> Left) Execute(List<CapacityItem> items)
    {
        using var logger = new RemovalLogger();
        // 콘솔 창이 뜨면 사용자가 멈춘 줄 알고 닫아 작업이 중간에 끊긴다.
        var executor = new CapacityActionExecutor(new ProcessRunner(hideWindow: true));
        var lines = new List<ResultLine>();
        var left = new List<string>();
        foreach (var item in items)
        {
            var result = executor.Execute(item);
            logger.LogLine($"[정리] {item.Category} ({item.Description}) -> {result.Message}");
            foreach (var file in result.Left.Take(100))
                logger.LogLine($"    남음: {file}");

            var status = result.Skipped ? "건너뜀" : !result.Success ? "실패" : result.Left.Count > 0 ? "일부 남음" : "완료";
            lines.Add(new ResultLine(status, item.Category, result.Message));
            if (item.AllowPartial)
                left.AddRange(result.Left);
        }
        return (lines, left);
    }

    private static ResultLine DeleteAtNextBoot(List<string> files)
    {
        var scheduled = LockedFiles.DeleteAtNextBoot(files);
        using var logger = new RemovalLogger();
        foreach (var file in scheduled)
            logger.LogLine($"[예약] {file} -> 다시 시작할 때 삭제");

        // '빠른 시작'이 켜진 PC는 껐다 켜도 예약한 삭제가 실행되지 않는다.
        return scheduled.Count == 0
            ? new ResultLine("실패", "남은 파일", "예약하지 못했습니다. 프로그램을 닫고 다시 정리하세요.")
            : new ResultLine("예약", "남은 파일", $"{scheduled.Count:N0}개({Ui.FormatSize(DiskUsage.OfFiles(scheduled))})를 다음에 지웁니다. PC를 끄지 말고 '다시 시작'을 누르세요.");
    }
}
