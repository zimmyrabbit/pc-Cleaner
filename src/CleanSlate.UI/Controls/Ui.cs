using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using CleanSlate.Core.Capacity;
using CleanSlate.UI.Theming;

namespace CleanSlate.UI.Controls;

public interface IThemed
{
    void ApplyTheme(Theme theme);
}

public static class Ui
{
    private static readonly Dictionary<(string, float, FontStyle), Font> Fonts = [];

    public static Theme Theme { get; private set; } = Theme.Dark;

    public static Font Font(float size = 9.5F, FontStyle style = FontStyle.Regular, string family = "맑은 고딕")
    {
        if (!Fonts.TryGetValue((family, size, style), out var font))
            Fonts[(family, size, style)] = font = new Font(family, size, style);
        return font;
    }

    public static void Apply(Control root, Theme theme)
    {
        Theme = theme;
        ApplyTo(root);
        root.Invalidate(true);
    }

    private static void ApplyTo(Control control)
    {
        (control as IThemed)?.ApplyTheme(Theme);
        foreach (Control child in control.Controls)
            ApplyTo(child);
    }

    public static void UseThemedTitleBar(Form form)
    {
        var dark = Theme.IsDark ? 1 : 0;
        DwmSetWindowAttribute(form.Handle, 20, ref dark, sizeof(int));

        // Windows 10은 활성 상태가 바뀔 때만 제목 줄을 다시 그린다.
        var active = Form.ActiveForm == form;
        SendMessage(form.Handle, 0x86, active ? 0 : 1, 0);
        SendMessage(form.Handle, 0x86, active ? 1 : 0, 0);
    }

    public static void UseThemedScrollBars(Control control)
    {
        if (control.IsHandleCreated)
            SetWindowTheme(control.Handle, Theme.IsDark ? "DarkMode_Explorer" : "Explorer", null);
    }

    public static GraphicsPath RoundedRect(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        var d = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
        if (d <= 0)
        {
            path.AddRectangle(bounds);
            return path;
        }

        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void FillRounded(Graphics g, Color color, RectangleF bounds, float radius)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0)
            return;

        // 표는 같은 Graphics로 칸을 이어 그리므로, 안티앨리어싱을 켠 채 두면 칸 경계에 틈이 보인다.
        var smoothing = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = RoundedRect(bounds, radius);
        using var brush = new SolidBrush(color);
        g.FillPath(brush, path);
        g.SmoothingMode = smoothing;
    }

    public static void DrawRounded(Graphics g, Color color, RectangleF bounds, float radius, float width = 1)
    {
        var smoothing = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = RoundedRect(bounds, radius);
        using var pen = new Pen(color, width);
        g.DrawPath(pen, path);
        g.SmoothingMode = smoothing;
    }

    public static string FormatSize(long bytes) => DiskUsage.Format(bytes);

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hwnd, string? subAppName, string? subIdList);

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hwnd, int message, nint wParam, nint lParam);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
