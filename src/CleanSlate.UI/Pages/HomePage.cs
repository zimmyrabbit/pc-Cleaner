using CleanSlate.UI.Controls;

namespace CleanSlate.UI.Pages;

public sealed class HomePage : Page
{
    private readonly ProgramsPage _programs;
    private readonly CleanupPage _cleanup;
    private readonly FilesPage _files;

    private readonly TextLabel _free = new(TextRole.Number);
    private readonly TextLabel _usage = new(TextRole.Muted);
    private readonly UsageBar _bar = new();
    private readonly List<Action> _refreshCards = [];

    public HomePage(ProgramsPage programs, CleanupPage cleanup, FilesPage files, Action<Page> open)
        : base("C드라이브 현황", "전체 검사를 누르면 지울 수 있는 것을 모두 찾습니다. 검사만으로는 아무것도 지우지 않습니다.")
    {
        (_programs, _cleanup, _files) = (programs, cleanup, files);
        AutoScroll = true;

        var scan = new FlatButton("전체 검사", ButtonKind.Primary);
        scan.Click += async (_, _) => await ScanAllAsync();
        Actions.Controls.Add(scan);

        var usage = new Card { Margin = new Padding(0, 6, 0, 12) };
        usage.AddRow(_free);
        usage.AddRow(_bar);
        usage.AddRow(_usage);
        AddRow(usage);

        var cards = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, Margin = new Padding(0) };
        cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        AddRow(cards);
        // 화면이 작으면 카드가 넘치지 않고 스크롤되게 한다.
        Layout += (_, _) => AutoScrollMinSize = new Size(0, cards.Bottom - AutoScrollPosition.Y + Padding.Bottom);
        HandleCreated += (_, _) => Ui.UseThemedScrollBars(this);
        AddRow(new Panel { Margin = new Padding(0), Height = 0 }, fill: true);

        AddCard("프로그램", "삭제해도 되는 프로그램", programs, () => _programs.RemovableBytes, () => $"{_programs.RemovableCount}개 삭제 가능");
        AddCard("캐시·임시 파일", "다시 만들어지는 파일", cleanup, () => _cleanup.ReclaimableBytes, () => "휴지통을 빼고 계산한 값");
        AddCard("큰 파일", "내가 만들거나 받은 큰 파일", files, () => _files.TotalBytes, () => $"내 폴더에 {_files.Count:N0}개");
        AddCard("휴지통", "비워야 공간이 생깁니다", cleanup, () => _cleanup.RecycleBinBytes, () => "비우면 되돌릴 수 없습니다");

        foreach (var page in new Page[] { programs, cleanup, files })
            page.Changed += RefreshSummary;
        RefreshSummary();

        void AddCard(string title, string idle, Page target, Func<long?> bytes, Func<string> detail)
        {
            var value = new TextLabel(TextRole.Number);
            var note = new TextLabel(TextRole.Muted);
            var button = new FlatButton("열기") { Anchor = AnchorStyles.Right, Margin = new Padding(8, 0, 0, 0), AccessibleName = $"{title} 열기" };
            button.Click += (_, _) => open(target);

            var index = cards.Controls.Count;
            var card = new Card { Margin = new Padding(0, 0, index % 2 == 0 ? 12 : 0, 12) };
            card.AddRow(new TextLabel(TextRole.Heading, title));
            card.AddRow(value);
            card.AddRow(note);
            card.ColumnCount = 2;
            card.ColumnStyles.Add(new ColumnStyle());
            card.Controls.Add(button, 1, 0);
            card.SetRowSpan(button, 3);
            cards.Controls.Add(card, index % 2, index / 2);

            _refreshCards.Add(() =>
            {
                value.Text = bytes() is { } size ? Ui.FormatSize(size) : "–";
                note.Text = bytes() is null ? idle : detail();
            });
        }
    }

    public void RefreshSummary()
    {
        var drive = new DriveInfo(Drive);
        var used = drive.TotalSize - drive.AvailableFreeSpace;
        var freeable = (_cleanup.ReclaimableBytes ?? 0) + (_cleanup.RecycleBinBytes ?? 0) + (_programs.RemovableBytes ?? 0);

        _free.Text = $"{Ui.FormatSize(drive.AvailableFreeSpace)} 남음";
        _usage.Text = $"{Ui.FormatSize(drive.TotalSize)} 중 {Ui.FormatSize(used)} 사용 ({(double)used / drive.TotalSize:P0})"
            + (freeable > 0 ? $"  ·  초록색은 정리하면 비는 공간, 최대 약 {Ui.FormatSize(freeable)} (큰 파일 제외)" : "");
        _bar.SetValues((double)used / drive.TotalSize, (double)freeable / drive.TotalSize);
        foreach (var refresh in _refreshCards)
            refresh();
    }

    private Task ScanAllAsync() => RunAsync("검사하는 중입니다. 파일이 많으면 몇 분 걸립니다.", async () =>
    {
        await _cleanup.ScanAsync();
        await _programs.ScanAsync();
        await _files.ScanAsync();
        Status = "검사가 끝났습니다. 아래에서 열어 지울 것을 고르세요.";
    });
}
