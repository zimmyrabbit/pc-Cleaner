using System.Diagnostics.CodeAnalysis;
using CleanSlate.UI.Theming;

namespace CleanSlate.UI.Controls;

public sealed class SearchBox : TableLayoutPanel, IThemed
{
    private readonly TextBox _input;

    [AllowNull]
    public override string Text
    {
        get => _input.Text;
        set => _input.Text = value;
    }

    public SearchBox(string placeholder)
    {
        _input = new TextBox { PlaceholderText = placeholder, AccessibleName = placeholder, BorderStyle = BorderStyle.None, AutoSize = false, Font = Ui.Font(), Width = 200, Margin = new Padding(0) };
        FitHeight();
        _input.FontChanged += (_, _) => FitHeight();
        _input.TextChanged += (_, e) => OnTextChanged(e);
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(12, 7, 12, 6);
        Margin = new Padding(4, 0, 0, 8);
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
        Controls.Add(_input);
    }

    private void FitHeight() => _input.Height = TextRenderer.MeasureText("가", _input.Font).Height + 2;

    public void ApplyTheme(Theme theme)
    {
        _input.BackColor = theme.Surface;
        _input.ForeColor = theme.TextPrimary;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? Ui.Theme.Background);
        var bounds = new RectangleF(0.5F, 0.5F, Width - 1.5F, Height - 1.5F);
        Ui.FillRounded(e.Graphics, Ui.Theme.Surface, bounds, LogicalToDeviceUnits(6));
        Ui.DrawRounded(e.Graphics, Ui.Theme.Border, bounds, LogicalToDeviceUnits(6));
    }
}
