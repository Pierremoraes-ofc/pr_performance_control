namespace Master.Models;

public enum ShortcutBarEdge { Bottom, Top, Left, Right }
public enum ShortcutBarAlignment { Start, Center, End }

public sealed class ShortcutBarConfig
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = "Barra de atalhos";
    public bool IsEnabled { get; set; } = true;
    public string Monitor { get; set; } = "";
    public ShortcutBarEdge Edge { get; set; }
    public ShortcutBarAlignment Alignment { get; set; } = ShortcutBarAlignment.Center;
    public int IconSize { get; set; } = 42;
    public int Margin { get; set; } = 12;
    public bool MagnifyIcons { get; set; } = true;
    public bool MagnifyOutsideBar { get; set; } = true;
    public int IconMagnificationPercent { get; set; } = DefaultIconMagnificationPercent;

    internal const int DefaultIconMagnificationPercent = 22;
    internal const int MaximumIconMagnificationPercent = 100;
    internal float IconMagnification => MagnifyIcons
        ? Math.Clamp(IconMagnificationPercent, 0, MaximumIconMagnificationPercent) / 100f
        : 0f;
    public List<ShortcutBarItem> Items { get; set; } = new();
    public HudWidgetConfig Appearance { get; set; } = new()
    {
        IsTopMost = false,
        ShowBorder = true,
        BorderColorHex = "#65666A",
        BorderOpacity = 145,
        BorderCornerRadius = 14,
        AreaOpacity = 85,
        EnableGlassEffect = true,
        GlassEffectType = 4,
        GlassBlurLevel = 32
    };

    public override string ToString() => Name;

    internal bool Vertical => Edge is ShortcutBarEdge.Left or ShortcutBarEdge.Right;
}

public sealed class ShortcutBarItem
{
    public string Name { get; set; } = "";
    public string Target { get; set; } = "";
    public string? IconPng { get; set; }
    public string? IconSourcePath { get; set; }
    public override string ToString() => Name;
}
