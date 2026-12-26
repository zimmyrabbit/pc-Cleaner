using CleanSlate.UI.Theming;

namespace CleanSlate.UI.Controls;

public sealed class Card : TableLayoutPanel, IThemed
{
    public Card()
    {
        ColumnCount = 1;
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Dock = DockStyle.Fill;
        Padding = new Padding(20, 16, 20, 16);
        Margin = new Padding(0, 0, 12, 12);
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
    }

    public void AddRow(Control control, bool fill = false)
    {
        RowStyles.Add(fill ? new RowStyle(SizeType.Percent, 100) : new RowStyle());
        Controls.Add(control, 0, RowCount++);
    }

    public void ApplyTheme(Theme theme) => BackColor = theme.Surface;

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? Ui.Theme.Background);
        Ui.FillRounded(e.Graphics, BackColor, new RectangleF(0, 0, Width - 1, Height - 1), LogicalToDeviceUnits(10));
    }
}
