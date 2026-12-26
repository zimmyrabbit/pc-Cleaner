using CleanSlate.Core.Rules;
using CleanSlate.UI.Controls;
using CleanSlate.UI.Theming;

namespace CleanSlate.UI.Pages;

public sealed class SettingsPage : Page
{
    private readonly ThemedTextBox _editor = new()
    {
        Multiline = true, ScrollBars = ScrollBars.Both, WordWrap = false, AcceptsTab = true, AcceptsReturn = true, MaxLength = 0,
        Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle, Font = Ui.Font(9.5F, family: "Consolas"), Margin = new Padding(0)
    };

    public SettingsPage(Action<Theme> setTheme, Action<ClassificationEngine> rulesChanged)
        : base("설정", "화면 색과 프로그램 분류 규칙을 바꿉니다.")
    {
        var light = new ToggleSwitch("밝은 화면");
        light.CheckedChanged += (_, _) => setTheme(light.Checked ? Theme.Light : Theme.Dark);
        Actions.Controls.Add(light);

        AddRow(new TextLabel(TextRole.Heading, "프로그램 분류 규칙") { Margin = new Padding(0, 10, 0, 4) });
        AddRow(new TextLabel(TextRole.Muted, "protected에 적은 이름은 잠겨서 지울 수 없고, caution은 주의로 나옵니다. *는 아무 글자나 뜻합니다.") { Margin = new Padding(0, 0, 0, 10) });

        var buttons = Flow();
        var save = new FlatButton("규칙 저장", ButtonKind.Primary);
        save.Click += (_, _) =>
        {
            try
            {
                var engine = ClassificationEngine.Parse(_editor.Text);
                RulesStore.Save(_editor.Text);
                rulesChanged(engine);
                Status = "규칙을 저장하고 지금 목록에 적용했습니다.";
            }
            catch (Exception ex) when (ex is System.Text.Json.JsonException or InvalidDataException or IOException or UnauthorizedAccessException)
            {
                Status = $"저장하지 않았습니다. 규칙 형식을 확인하세요: {ex.Message}";
            }
        };
        var revert = new FlatButton("기본 규칙 불러오기");
        revert.Click += (_, _) =>
        {
            Show(RulesStore.DefaultText());
            Status = "기본 규칙을 불러왔습니다. 적용하려면 규칙 저장을 누르세요.";
        };
        buttons.Controls.AddRange([save, revert]);
        AddRow(buttons);
        AddRow(_editor, fill: true);
        Show(RulesStore.LoadText());
    }

    private void Show(string json) => _editor.Text = json.ReplaceLineEndings("\r\n");
}
