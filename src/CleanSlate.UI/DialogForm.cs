using CleanSlate.UI.Controls;

namespace CleanSlate.UI;

public class DialogForm : Form
{
    private readonly TableLayoutPanel _layout = new() { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(24, 20, 24, 20) };

    protected FlowLayoutPanel Buttons { get; } = new()
    {
        AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Margin = new Padding(0, 14, 0, 0)
    };

    public DialogForm(string title)
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = title;
        Font = Ui.Font();
        ClientSize = new Size(820, 560);
        MinimumSize = new Size(560, 400);
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        ShowIcon = false;
        MinimizeBox = false;
        _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
    }

    public void AddRow(Control control, bool fill = false)
    {
        _layout.RowStyles.Add(fill ? new RowStyle(SizeType.Percent, 100) : new RowStyle());
        _layout.Controls.Add(control, 0, _layout.RowCount++);
    }

    // 내용을 다 넣은 뒤 한 번 부른다 — 배율은 이 시점의 모든 컨트롤에 적용된다.
    public void Finish()
    {
        var close = new FlatButton("닫기", ButtonKind.Primary) { DialogResult = DialogResult.OK, Margin = new Padding(8, 0, 0, 0) };
        Buttons.Controls.Add(close);
        AddRow(Buttons);
        CancelButton = close;
        Controls.Add(_layout);
        BackColor = Ui.Theme.Background;
        Ui.Apply(this, Ui.Theme);
        ResumeLayout(false);
        PerformLayout();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Ui.UseThemedTitleBar(this);
    }
}
