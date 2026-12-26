namespace CleanSlate.UI.Theming;

public sealed class Theme
{
    public required bool IsDark { get; init; }
    public required Color Background { get; init; }
    public required Color Sidebar { get; init; }
    public required Color Surface { get; init; }
    public required Color SurfaceAlt { get; init; }
    public required Color Hover { get; init; }
    public required Color Selection { get; init; }
    public required Color Border { get; init; }
    public required Color TextPrimary { get; init; }
    public required Color TextSecondary { get; init; }
    public required Color Accent { get; init; }
    public required Color AccentText { get; init; }
    public required Color Good { get; init; }
    public required Color Warning { get; init; }
    public required Color Danger { get; init; }

    public static readonly Theme Dark = new()
    {
        IsDark = true,
        Background = Color.FromArgb(17, 20, 24),
        Sidebar = Color.FromArgb(12, 14, 17),
        Surface = Color.FromArgb(25, 29, 35),
        SurfaceAlt = Color.FromArgb(34, 39, 47),
        Hover = Color.FromArgb(32, 37, 45),
        Selection = Color.FromArgb(35, 50, 72),
        Border = Color.FromArgb(46, 52, 62),
        TextPrimary = Color.FromArgb(236, 239, 243),
        TextSecondary = Color.FromArgb(154, 163, 175),
        Accent = Color.FromArgb(59, 118, 230),
        AccentText = Color.White,
        Good = Color.FromArgb(76, 187, 138),
        Warning = Color.FromArgb(226, 168, 64),
        Danger = Color.FromArgb(214, 72, 72)
    };

    public static readonly Theme Light = new()
    {
        IsDark = false,
        Background = Color.FromArgb(244, 246, 249),
        Sidebar = Color.FromArgb(233, 236, 241),
        Surface = Color.White,
        SurfaceAlt = Color.FromArgb(236, 239, 244),
        Hover = Color.FromArgb(243, 246, 250),
        Selection = Color.FromArgb(219, 231, 252),
        Border = Color.FromArgb(212, 217, 225),
        TextPrimary = Color.FromArgb(26, 31, 38),
        TextSecondary = Color.FromArgb(92, 101, 114),
        Accent = Color.FromArgb(37, 96, 212),
        AccentText = Color.White,
        Good = Color.FromArgb(24, 128, 84),
        Warning = Color.FromArgb(166, 104, 8),
        Danger = Color.FromArgb(196, 48, 48)
    };
}
