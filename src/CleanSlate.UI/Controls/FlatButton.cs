using System.Drawing.Drawing2D;

namespace CleanSlate.UI.Controls;

public enum ButtonKind { Primary, Secondary, Danger, Chip, Nav }

public sealed class FlatButton : Button
{
    private bool _hover;
    private bool _pressed;
    private bool _selected;

    public ButtonKind Kind { get; set; }

    // Segoe MDL2 Assets 글리프 (Windows 10/11 기본 글꼴)
    public string? Glyph { get; init; }

    public bool Selected
    {
        get => _selected;
        set { _selected = value; Invalidate(); }
    }

    public FlatButton(string text, ButtonKind kind = ButtonKind.Secondary)
    {
        Text = text;
        Kind = kind;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Font = Ui.Font(kind == ButtonKind.Nav ? 10F : 9.5F);
        Margin = new Padding(0, 0, kind == ButtonKind.Nav ? 0 : 8, kind == ButtonKind.Nav ? 4 : 8);
        Cursor = Cursors.Hand;
        UseMnemonic = false;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var text = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPrefix);
        var padX = LogicalToDeviceUnits(Kind == ButtonKind.Chip ? 12 : 16);
        var padY = LogicalToDeviceUnits(Kind switch { ButtonKind.Chip => 6, ButtonKind.Nav => 10, _ => 8 });
        var glyph = Glyph is null ? 0 : LogicalToDeviceUnits(28);
        return new Size(text.Width + glyph + padX * 2, text.Height + padY * 2);
    }

    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
    protected override void OnMouseEnter(EventArgs e) { _hover = true; base.OnMouseEnter(e); Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; base.OnMouseLeave(e); Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { _pressed = true; base.OnMouseDown(e); Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; base.OnMouseUp(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Ui.Theme.Background);

        var (fill, border, text) = Colors();
        var bounds = new RectangleF(0.5F, 0.5F, Width - 1, Height - 1);
        var radius = Kind == ButtonKind.Chip ? Height / 2F : LogicalToDeviceUnits(6);

        Ui.FillRounded(g, fill, bounds, radius);
        if (border != fill)
            Ui.DrawRounded(g, border, bounds, radius);

        if (Focused && ShowFocusCues)
        {
            using var path = Ui.RoundedRect(RectangleF.Inflate(bounds, -2, -2), radius);
            using var pen = new Pen(text) { DashStyle = DashStyle.Dot };
            g.DrawPath(pen, path);
        }

        var area = ClientRectangle;
        var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
        if (Glyph is not null)
        {
            var pad = LogicalToDeviceUnits(14);
            var glyphWidth = LogicalToDeviceUnits(28);
            TextRenderer.DrawText(g, Glyph, Ui.Font(Font.Size + 1, FontStyle.Regular, "Segoe MDL2 Assets"), new Rectangle(pad, 0, glyphWidth, Height), text, flags | TextFormatFlags.Left);
            area = new Rectangle(pad + glyphWidth, 0, Width - pad - glyphWidth, Height);
            flags |= TextFormatFlags.Left;
        }
        else
        {
            flags |= TextFormatFlags.HorizontalCenter;
        }

        TextRenderer.DrawText(g, Text, Font, area, text, flags);
    }

    private (Color Fill, Color Border, Color Text) Colors()
    {
        var t = Ui.Theme;
        if (!Enabled)
            return (t.SurfaceAlt, t.SurfaceAlt, Blend(t.TextSecondary, t.SurfaceAlt, 0.4F));

        return Kind switch
        {
            ButtonKind.Primary => Solid(t.Accent),
            ButtonKind.Danger => Solid(t.Danger),
            ButtonKind.Nav => _selected ? (t.Selection, t.Selection, t.TextPrimary)
                : _hover ? (t.Surface, t.Surface, t.TextPrimary)
                : (Parent!.BackColor, Parent.BackColor, t.TextSecondary),
            ButtonKind.Chip when _selected => (t.Accent, t.Accent, t.AccentText),
            _ => (_pressed ? t.Selection : _hover ? t.SurfaceAlt : t.Surface, t.Border, t.TextPrimary)
        };

        (Color, Color, Color) Solid(Color color)
        {
            var fill = _pressed ? Blend(color, Color.Black, 0.2F) : _hover ? Blend(color, Color.White, 0.12F) : color;
            return (fill, fill, t.AccentText);
        }
    }

    private static Color Blend(Color a, Color b, float amount) => Color.FromArgb(
        (int)(a.R + (b.R - a.R) * amount), (int)(a.G + (b.G - a.G) * amount), (int)(a.B + (b.B - a.B) * amount));
}
