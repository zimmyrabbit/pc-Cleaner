using CleanSlate.UI.Theming;

namespace CleanSlate.UI.Controls;

public enum TextRole { Title, Heading, Number, Body, Muted }

// 높이를 고정하지 않는 라벨 — 배율이나 글꼴 크기가 바뀌어도 글자가 잘리지 않는다.
public sealed class TextLabel : Label, IThemed
{
    private readonly TextRole _role;

    public TextLabel(TextRole role, string text = "")
    {
        _role = role;
        Text = text;
        AutoSize = true;
        UseMnemonic = false;
        Anchor = AnchorStyles.Left | AnchorStyles.Right;
        Margin = new Padding(0, 0, 0, 4);
        Font = role switch
        {
            TextRole.Title => Ui.Font(17F, FontStyle.Bold),
            TextRole.Heading => Ui.Font(10.5F, FontStyle.Bold),
            TextRole.Number => Ui.Font(20F, FontStyle.Bold),
            _ => Ui.Font()
        };
    }

    // 기본 라벨은 글자 크기마다 왼쪽 여백이 달라 줄이 어긋난다.
    protected override void OnPaint(PaintEventArgs e) =>
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, ForeColor,
            TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak | TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

    public void ApplyTheme(Theme theme) => ForeColor = _role == TextRole.Muted ? theme.TextSecondary : theme.TextPrimary;
}
