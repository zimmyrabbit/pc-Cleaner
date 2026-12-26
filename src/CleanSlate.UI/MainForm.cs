using CleanSlate.UI.Controls;
using CleanSlate.UI.Pages;
using CleanSlate.UI.Theming;

namespace CleanSlate.UI;

public sealed class MainForm : Form
{
    private readonly Sidebar _sidebar = new();
    private readonly Panel _content = new() { Dock = DockStyle.Fill };
    private readonly List<(FlatButton Button, Page Page)> _pages = [];

    public MainForm()
    {
        SuspendLayout();
        // 기준 배율을 명시해야 125%·150% 화면에서 글자와 함께 칸도 커진다.
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = Ui.Font();
        Text = "CleanSlate";
        ShowIcon = false;
        ClientSize = new Size(1200, 740);
        MinimumSize = new Size(900, 560);
        StartPosition = FormStartPosition.CenterScreen;

        var programs = new ProgramsPage();
        var cleanup = new CleanupPage();
        var files = new FilesPage();
        var home = new HomePage(programs, cleanup, files, ShowPage);

        AddPage("홈", "\uE80F", home);
        AddPage("프로그램", "\uE71D", programs);
        AddPage("캐시·임시 파일", "\uE74D", cleanup);
        AddPage("큰 파일", "\uE8A5", files);
        AddPage("폴더 분석", "\uE8B7", new FoldersPage());
        AddPage("실행 기록", "\uE81C", new HistoryPage());
        AddPage("설정", "\uE713", new SettingsPage(SetTheme, programs.Reclassify));

        _sidebar.Add(new Panel { Height = 0, Margin = new Padding(0) });

        Controls.Add(_content);
        Controls.Add(_sidebar);
        SetTheme(Theme.Dark);
        ShowPage(home);
        ResumeLayout(false);
        PerformLayout();
    }

    private void AddPage(string title, string glyph, Page page)
    {
        var button = new FlatButton(title, ButtonKind.Nav) { Glyph = glyph, Dock = DockStyle.Fill };
        button.Click += (_, _) => ShowPage(page);
        _sidebar.Add(button);
        _content.Controls.Add(page);
        _pages.Add((button, page));
    }

    private void ShowPage(Page target)
    {
        foreach (var (button, page) in _pages)
        {
            page.Visible = page == target;
            button.Selected = page == target;
        }
        (target as HomePage)?.RefreshSummary();
    }

    private void SetTheme(Theme theme)
    {
        BackColor = theme.Background;
        Ui.Apply(this, theme);
        if (IsHandleCreated)
            Ui.UseThemedTitleBar(this);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Ui.UseThemedTitleBar(this);
    }

    // 배율이 높은 노트북에서는 기본 크기가 화면보다 커질 수 있다.
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        var area = Screen.FromControl(this).WorkingArea;
        MinimumSize = new Size(Math.Min(MinimumSize.Width, area.Width), Math.Min(MinimumSize.Height, area.Height));
        Size = new Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height));
        Location = new Point(area.X + (area.Width - Width) / 2, area.Y + (area.Height - Height) / 2);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_pages.Any(p => p.Page.IsBusy) && e.CloseReason == CloseReason.UserClosing
            && MessageBox.Show(this, "아직 작업 중입니다. 그래도 끝낼까요?", "CleanSlate", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            e.Cancel = true;
        base.OnFormClosing(e);
    }

    private sealed class Sidebar : TableLayoutPanel, IThemed
    {
        public Sidebar()
        {
            Dock = DockStyle.Left;
            Width = 220;
            Padding = new Padding(12, 20, 12, 12);
            ColumnCount = 1;
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Add(new TextLabel(TextRole.Heading, "CleanSlate") { Font = Ui.Font(13F, FontStyle.Bold), Margin = new Padding(12, 0, 0, 18) });
        }

        public void Add(Control control)
        {
            RowStyles.Add(new RowStyle());
            Controls.Add(control, 0, RowCount++);
        }

        public void ApplyTheme(Theme theme) => BackColor = theme.Sidebar;
    }
}
