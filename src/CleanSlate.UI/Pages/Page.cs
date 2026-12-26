using CleanSlate.UI.Controls;
using CleanSlate.UI.Theming;

namespace CleanSlate.UI.Pages;

// 모든 화면의 공통 틀: 제목 / 설명 / 버튼 줄 / 진행 표시 / 본문.
// 높이는 전부 내용에 맞춰 늘어나므로 배율이 달라도 겹치거나 잘리지 않는다.
public abstract class Page : TableLayoutPanel, IThemed
{
    protected const string Drive = @"C:\";

    private readonly BusyBar _busyBar = new();
    private readonly TextLabel _status;

    protected FlowLayoutPanel Actions { get; } = Flow();

    public bool IsBusy { get; private set; }

    // 스캔이나 정리가 끝나 요약 숫자가 바뀌었을 때.
    public event Action? Changed;

    protected Page(string title, string description)
    {
        Dock = DockStyle.Fill;
        Padding = new Padding(28, 22, 28, 20);
        Visible = false;
        DoubleBuffered = true;
        ColumnCount = 1;
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _status = new TextLabel(TextRole.Muted, description) { Margin = new Padding(0, 0, 0, 14) };
        AddRow(new TextLabel(TextRole.Title, title));
        AddRow(_status);
        AddRow(Actions);
        AddRow(_busyBar);
    }

    public void ApplyTheme(Theme theme) => Ui.UseThemedScrollBars(this);

    protected static FlowLayoutPanel Flow() => new()
    {
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        Dock = DockStyle.Fill,
        Margin = new Padding(0, 0, 0, 2)
    };

    protected void AddRow(Control control, bool fill = false)
    {
        RowStyles.Add(fill ? new RowStyle(SizeType.Percent, 100) : new RowStyle());
        Controls.Add(control, 0, RowCount++);
    }

    protected string Status { set => _status.Text = value; }

    protected void OnChanged() => Changed?.Invoke();

    // 오래 걸리는 작업은 UI를 막지 않게 뒤에서 돌린다. 도는 동안 버튼은 전부 잠근다.
    protected async Task RunAsync(string message, Func<Task> work)
    {
        if (IsBusy)
            return;

        IsBusy = true;
        Status = message;
        Actions.Enabled = false;
        _busyBar.Running = true;
        try
        {
            await work();
        }
        catch (Exception ex)
        {
            Status = $"작업을 마치지 못했습니다: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
            _busyBar.Running = false;
            Actions.Enabled = true;
            OnChanged();
        }
    }

    protected bool Confirm(string text, string title) =>
        MessageBox.Show(this, text, title, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;

    protected static long FreeBytes => new DriveInfo(Drive).AvailableFreeSpace;
}
