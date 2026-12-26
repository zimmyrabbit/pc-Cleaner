namespace CleanSlate.UI.Controls;

// 얼마나 걸릴지 알 수 없는 작업용 진행 표시.
public sealed class BusyBar : Control
{
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 30 };
    private float _position;

    public BusyBar()
    {
        Height = 3;
        Anchor = AnchorStyles.Left | AnchorStyles.Right;
        Margin = new Padding(0, 0, 0, 8);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        _timer.Tick += (_, _) => { _position = (_position + 0.012F) % 1.3F; Invalidate(); };
    }

    public bool Running
    {
        get => _timer.Enabled;
        set { _timer.Enabled = value; _position = 0; Invalidate(); }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? Ui.Theme.Background);
        if (!Running)
            return;

        using var brush = new SolidBrush(Ui.Theme.Accent);
        e.Graphics.FillRectangle(brush, (_position - 0.3F) * Width, 0, Width * 0.3F, Height);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}
