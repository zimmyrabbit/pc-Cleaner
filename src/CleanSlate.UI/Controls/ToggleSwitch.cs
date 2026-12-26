namespace CleanSlate.UI.Controls;

public sealed class ToggleSwitch : CheckBox
{
    public ToggleSwitch(string text)
    {
        Text = text;
        AutoSize = true;
        Font = Ui.Font();
        Margin = new Padding(0, 7, 16, 8);
        Cursor = Cursors.Hand;
        UseMnemonic = false;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    private Size Track => new(LogicalToDeviceUnits(36), LogicalToDeviceUnits(20));

    public override Size GetPreferredSize(Size proposedSize)
    {
        var text = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPrefix);
        return new Size(Track.Width + LogicalToDeviceUnits(8) + text.Width, Math.Max(Track.Height, text.Height) + 2);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var t = Ui.Theme;
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? t.Background);

        var track = new RectangleF(0, (Height - Track.Height) / 2F, Track.Width - 1, Track.Height - 1);
        Ui.FillRounded(g, Checked ? t.Accent : t.Border, track, track.Height / 2);

        var knob = track.Height - LogicalToDeviceUnits(6);
        var x = Checked ? track.Right - knob - LogicalToDeviceUnits(3) : track.X + LogicalToDeviceUnits(3);
        using (var brush = new SolidBrush(Color.White))
            g.FillEllipse(brush, x, track.Y + (track.Height - knob) / 2, knob, knob);

        var left = Track.Width + LogicalToDeviceUnits(8);
        var text = new Rectangle(left, 0, Width - left, Height);
        TextRenderer.DrawText(g, Text, Font, text, t.TextPrimary, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
        if (Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(g, text);
    }
}
