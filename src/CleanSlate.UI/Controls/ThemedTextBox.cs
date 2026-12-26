using CleanSlate.UI.Theming;

namespace CleanSlate.UI.Controls;

public sealed class ThemedTextBox : TextBox, IThemed
{
    public void ApplyTheme(Theme theme)
    {
        BackColor = theme.Surface;
        ForeColor = theme.TextPrimary;
        Ui.UseThemedScrollBars(this);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Ui.UseThemedScrollBars(this);
    }
}
