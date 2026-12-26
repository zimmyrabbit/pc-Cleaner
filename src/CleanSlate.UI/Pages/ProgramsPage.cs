using CleanSlate.Core.Export;
using CleanSlate.Core.Models;
using CleanSlate.Core.Removal;
using CleanSlate.Core.Rules;
using CleanSlate.Core.Scanners;
using CleanSlate.UI.Controls;

namespace CleanSlate.UI.Pages;

public sealed class ProgramsPage : Page
{
    private const string Removable = "삭제 가능", Caution = "주의", Protected = "보호", Store = "Store 앱";

    private readonly ListGrid _grid;
    private readonly SearchBox _search = new("이름이나 회사로 찾기");
    private readonly ToggleSwitch _dryRun = new("미리보기만 (지우지 않음)") { Checked = true };
    private readonly FlatButton _remove = new("선택 제거") { Enabled = false };
    private readonly Dictionary<string, FlatButton> _filters = [];

    private List<InstalledProgram> _programs = [];
    private List<AppxPackageInfo> _packages = [];
    private ClassificationEngine _engine = ClassificationEngine.Parse(RulesStore.LoadText());
    private string _filter = Removable;
    private bool _scanned;

    public long? RemovableBytes => _scanned ? _programs.Where(p => p.Classification == Classification.Removable).Sum(p => (p.EstimatedSizeKb ?? 0) * 1024) : null;
    public int RemovableCount => _programs.Count(p => p.Classification == Classification.Removable);

    // 목록 한 줄 — 일반 프로그램과 Store 앱을 같은 모양으로 다룬다.
    private sealed record Row(string Name, string? Publisher, string? Version, long? SizeBytes, Classification Classification, string Reason, Func<bool> IsSelected, Action<bool> Select);

    public ProgramsPage() : base("프로그램", "직접 설치한 프로그램을 찾습니다. 드라이버처럼 지우면 안 되는 것은 '보호'로 잠겨 선택되지 않습니다.")
    {
        var scan = new FlatButton("검사", ButtonKind.Primary);
        scan.Click += async (_, _) => await ScanAsync();
        var selectAll = new FlatButton("삭제 가능 모두 선택");
        selectAll.Click += (_, _) => { SetFilter(Removable); _grid!.CheckWhere<Row>(r => r.Classification == Classification.Removable); };
        var clear = new FlatButton("선택 해제");
        clear.Click += (_, _) => ClearSelection();
        var export = new FlatButton("CSV 저장");
        export.Click += (_, _) => ExportCsv();
        _dryRun.CheckedChanged += (_, _) => UpdateButton();
        _remove.Click += async (_, _) => await RemoveAsync();
        Actions.Controls.AddRange([scan, selectAll, clear, export, _dryRun, _remove]);

        var filters = Flow();
        foreach (var name in new[] { Removable, Caution, Protected, Store })
        {
            var button = new FlatButton(name, ButtonKind.Chip);
            button.Click += (_, _) => SetFilter(name);
            _filters[name] = button;
            filters.Controls.Add(button);
        }
        _search.TextChanged += (_, _) => ShowRows();
        filters.Controls.Add(_search);
        AddRow(filters);

        _grid = new ListGrid
        {
            EmptyText = "검사를 누르면 설치된 프로그램이 나옵니다.",
            StatusColor = s => s switch { Removable => Ui.Theme.Good, Caution => Ui.Theme.Warning, _ => Ui.Theme.TextSecondary }
        }
            .AddCheckColumn()
            .AddColumn("이름", 31, 140)
            .AddColumn("크기", 10, 76, ColumnKind.Size)
            .AddColumn("상태", 11, 96, ColumnKind.Status)
            .AddColumn("만든 곳", 19, 70)
            .AddColumn("버전", 11, 70)
            .AddColumn("지우면", 26, 90);
        _grid.CheckedChanged += UpdateButton;
        AddRow(_grid, fill: true);
        ShowRows();
    }

    public Task ScanAsync() => RunAsync("설치된 프로그램과 크기를 확인하는 중입니다.", LoadAsync);

    private async Task LoadAsync()
    {
        (_programs, _packages) = await Task.Run(() =>
        {
            var programs = new RegistryUninstallScanner().Scan();
            var packages = new AppxScanner().Scan(allUsers: IsAdministrator());
            ProgramSizer.FillMissingSizes(programs, packages);
            return (programs, packages);
        });
        _scanned = true;
        Reclassify(_engine);
    }

    public void Reclassify(ClassificationEngine engine)
    {
        _engine = engine;
        foreach (var program in _programs)
            engine.Classify(program);
        foreach (var package in _packages)
            engine.Classify(package);
        foreach (var program in _programs.Where(p => p.Classification == Classification.Protected))
            program.IsSelected = false;
        foreach (var package in _packages.Where(p => p.Classification == Classification.Protected))
            package.IsSelected = false;
        ShowRows();
        OnChanged();
    }

    private void SetFilter(string filter)
    {
        _filter = filter;
        _search.Text = "";
        ShowRows();
    }

    private void ShowRows()
    {
        var visible = _programs.Where(p => !p.IsHiddenByDefault).ToList();
        var counts = new Dictionary<string, int>
        {
            [Removable] = visible.Count(p => p.Classification == Classification.Removable),
            [Caution] = visible.Count(p => p.Classification == Classification.Caution),
            [Protected] = visible.Count(p => p.Classification == Classification.Protected),
            [Store] = _packages.Count
        };
        foreach (var (name, button) in _filters)
        {
            button.Text = _scanned ? $"{name} {counts[name]}" : name;
            button.Selected = name == _filter;
        }

        var rows = _filter == Store
            ? _packages.Select(p => new Row(p.Name, p.Publisher, null, p.SizeBytes, p.Classification, p.ClassificationReason, () => p.IsSelected, v => p.IsSelected = v))
            : visible.Where(p => StatusOf(p.Classification) == _filter)
                .Select(p => new Row(p.DisplayName, p.Publisher, p.DisplayVersion, p.EstimatedSizeKb is > 0 ? p.EstimatedSizeKb * 1024 : null, p.Classification, p.ClassificationReason, () => p.IsSelected, v => p.IsSelected = v));

        // 좁은 화면에서도 제목이 잘리지 않게 이유가 있는 목록에서는 버전을 뺀다.
        _grid.Columns[_grid.ColumnCount - 2].Visible = _filter == Removable;
        _grid.Columns[_grid.ColumnCount - 1].Visible = _filter != Removable;

        var keyword = _search.Text.Trim();
        _grid.SetItems(
            rows.Where(r => keyword.Length == 0 || r.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase) || r.Publisher?.Contains(keyword, StringComparison.OrdinalIgnoreCase) == true)
                .OrderByDescending(r => r.SizeBytes ?? -1),
            r => [r.Name, r.SizeBytes, StatusOf(r.Classification), r.Publisher, r.Version, r.Reason],
            r => r.IsSelected(), (r, v) => r.Select(v), r => r.Classification != Classification.Protected);

        if (_scanned)
            Status = $"삭제 가능한 프로그램 {counts[Removable]}개, 약 {Ui.FormatSize(RemovableBytes ?? 0)}. 크기를 알 수 없는 프로그램은 '-'로 나옵니다.";
        UpdateButton();
    }

    private static string StatusOf(Classification classification) => classification switch
    {
        Classification.Protected => Protected,
        Classification.Caution => Caution,
        _ => Removable
    };

    private void ClearSelection()
    {
        foreach (var program in _programs) program.IsSelected = false;
        foreach (var package in _packages) package.IsSelected = false;
        ShowRows();
    }

    private List<InstalledProgram> SelectedPrograms => _programs.Where(p => p.IsSelected).ToList();
    private List<AppxPackageInfo> SelectedPackages => _packages.Where(p => p.IsSelected).ToList();

    // 다른 필터에서 고른 것도 함께 지워지므로 버튼에는 항상 전체 선택 개수를 보여준다.
    private void UpdateButton()
    {
        var (programs, packages) = (SelectedPrograms, SelectedPackages);
        var count = programs.Count + packages.Count;
        var bytes = programs.Sum(p => (p.EstimatedSizeKb ?? 0) * 1024) + packages.Sum(p => p.SizeBytes ?? 0);
        _remove.Enabled = count > 0;
        _remove.Kind = _dryRun.Checked ? ButtonKind.Secondary : ButtonKind.Danger;
        _remove.Text = count == 0 ? "선택 제거" : $"{count}개 {(_dryRun.Checked ? "제거 미리보기" : "제거")} ({Ui.FormatSize(bytes)})";
        _remove.Invalidate();
    }

    private void ExportCsv()
    {
        using var dialog = new SaveFileDialog { Filter = "CSV 파일 (*.csv)|*.csv", FileName = $"cleanslate-{DateTime.Now:yyyyMMdd_HHmmss}.csv" };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            CsvExporter.Export(_programs, dialog.FileName);
    }

    private async Task RemoveAsync()
    {
        var (programs, packages, dryRun) = (SelectedPrograms, SelectedPackages, _dryRun.Checked);
        var names = programs.Select(p => p.DisplayName).Concat(packages.Select(p => p.Name)).ToList();
        if (!dryRun && !Confirm(
            $"{names.Count}개를 실제로 제거합니다.\n\n" + string.Join("\n", names.Take(12).Select(n => $"•  {n}")) + (names.Count > 12 ? $"\n   외 {names.Count - 12}개" : "")
            + "\n\n먼저 복원 지점을 만든 뒤 하나씩 제거합니다. 제거 창이 뜨는 프로그램은 직접 눌러 마쳐야 다음으로 넘어갑니다.\n\n계속할까요?", "제거 확인"))
            return;

        await RunAsync(dryRun ? "실행할 명령을 확인하는 중입니다." : "복원 지점을 만드는 중입니다.", async () =>
        {
            if (!dryRun)
            {
                var restorePoint = await Task.Run(() => new RestorePointService().TryCreate());
                if (!restorePoint.Success && !Confirm($"복원 지점을 만들지 못했습니다.\n{restorePoint.Message}\n\n복원 지점 없이 계속할까요?", "복원 지점 실패"))
                {
                    Status = "제거를 취소했습니다. 지워진 것은 없습니다.";
                    return;
                }
            }

            var before = FreeBytes;
            var progress = new Progress<RemovalProgress>(p => Status = p.CurrentItem.Length == 0 ? "마무리하는 중입니다." : $"{p.Completed + 1}/{p.Total} 제거 중: {p.CurrentItem}");
            var options = new RemovalOptions(dryRun, AllUsersAppx: IsAdministrator());
            var result = await Task.Run(() => new RemovalOrchestrator(_engine).Run(programs, packages, options, progress));
            var after = FreeBytes;
            if (!dryRun)
                await LoadAsync();

            var lines = result.ProgramResults.Concat(result.AppxResults).Select(ToLine).ToList();
            using var dialog = new ResultForm(
                dryRun ? "미리보기 결과" : "제거 결과",
                dryRun ? "아직 지운 것은 없습니다. 실제로 지우려면 '미리보기만'을 끄고 다시 누르세요." : $"남은 공간 {Ui.FormatSize(before)} → {Ui.FormatSize(after)}",
                lines, result.Leftovers);
            dialog.ShowDialog(this);
            ShowRows();
        });
    }

    private static ResultLine ToLine(RemovalResult result) => result.Outcome switch
    {
        RemovalOutcome.DryRun => new("예정", result.DisplayName, result.Command ?? ""),
        RemovalOutcome.Success => new("완료", result.DisplayName, "제거했습니다."),
        RemovalOutcome.RebootRequired => new("완료", result.DisplayName, "다시 시작해야 제거가 끝납니다."),
        RemovalOutcome.SkippedProtected => new("건너뜀", result.DisplayName, result.Detail ?? ""),
        _ => new("실패", result.DisplayName, result.Detail ?? $"제거 프로그램이 오류로 끝났습니다 (코드 {result.ExitCode}).")
    };

    private static bool IsAdministrator()
    {
        using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
        return new System.Security.Principal.WindowsPrincipal(identity).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
    }
}
