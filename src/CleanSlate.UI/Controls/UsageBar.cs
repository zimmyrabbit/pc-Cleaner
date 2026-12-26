namespace CleanSlate.UI.Controls;

public sealed class UsageBar : Control
{
    private double _used;
    private double _reclaimable;

    public UsageBar()
    {
        Height = 14;
        Anchor = AnchorStyles.Left | AnchorStyles.Right;
        Margin = new Padding(0, 6, 0, 10);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    // 둘 다 0~1. reclaimable은 used 안에서 지울 수 있는 부분이다.
    public void SetValues(double used, double reclaimable = 0)
    {
        _used = Math.Clamp(used, 0, 1);
        _reclaimable = Math.Clamp(reclaimable, 0, _used);
        Invalidate();
    }

    public static Color ColorFor(double used) =>
        used >= 0.9 ? Ui.Theme.Danger : used >= 0.75 ? Ui.Theme.Warning : Ui.Theme.Accent;

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Ui.Theme.Background);

        var track = new RectangleF(0, 0, Width - 1, Height - 1);
        using var clip = Ui.RoundedRect(track, track.Height / 2);
        Ui.FillRounded(g, Ui.Theme.Border, track, track.Height / 2);
        g.SetClip(clip);

        var usedWidth = (float)(track.Width * _used);
        var freeableWidth = (float)(track.Width * _reclaimable);
        using var used = new SolidBrush(ColorFor(_used));
        using var freeable = new SolidBrush(Ui.Theme.Good);
        g.FillRectangle(used, 0, 0, usedWidth - freeableWidth, Height);
        g.FillRectangle(freeable, usedWidth - freeableWidth, 0, freeableWidth, Height);
    }
}
