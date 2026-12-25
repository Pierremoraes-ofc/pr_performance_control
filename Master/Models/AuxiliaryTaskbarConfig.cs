namespace Master.Models;

public enum AuxiliaryTaskbarItemKind
{
    Start, Favorites, Recent, Games, InstalledApps, Windows, Shortcut, Sensor, Clock, Weather, System, Battery, Menu, Widget, WindowsControl,
    MediaPlayer, AudioWave
}

public enum AuxiliaryTaskbarDisplay { Default, Label, Icon, Value, Line, Bars, Image, Widget, MediaControls, AudioWave }
public enum AuxiliaryTaskbarPopupAlignment { Start, Center, End }

public sealed class AuxiliaryTaskbarEffects
{
    public HudEffectTarget Glow { get; set; }
    public HudEffectTarget Pulse { get; set; }
    public HudEffectTarget Flicker { get; set; }
    public int Speed { get; set; } = 3;
    public int? PulseSeconds { get; set; }
    public int? FlickerSeconds { get; set; }
    public bool RandomizeFlicker { get; set; } = true;

    internal HudWidgetConfig ToWidgetEffects() => new()
    {
        EnableHoverGlowEffect = Glow != 0,
        EnableBreathingEffect = Pulse != 0,
        EnableBadContactEffect = Flicker != 0,
        HoverGlowTargets = Glow,
        BreathingTargets = Pulse,
        BadContactTargets = Flicker,
        GlowSpeed = Speed,
        BreathingIntervalSeconds = PulseSeconds,
        FlickerIntervalSeconds = FlickerSeconds,
        RandomizeFlickerInterval = RandomizeFlicker
    };
}

public sealed class AuxiliaryTaskbarItem
{
    public AuxiliaryTaskbarItemKind Kind { get; set; }
    public string Name { get; set; } = "";
    public string Value { get; set; } = "";
    public string? IconPng { get; set; }
    public int? BuiltInIcon { get; set; }
    public string? IconColor { get; set; }
    public string? TextColor { get; set; }
    public string? ChartColor { get; set; }
    public AuxiliaryTaskbarDisplay Display { get; set; }
    public string Metric { get; set; } = "";
    public bool AlignEnd { get; set; }
    public bool? ShowName { get; set; }
    public bool? ShowIcon { get; set; }
    public bool? MediaOnlyWhilePlaying { get; set; }
    public int DisplayWidth { get; set; } = 110;
    public AuxiliaryTaskbarEffects Effects { get; set; } = new();
    public HudWidgetConfig? WaveSettings { get; set; }
    public DesktopCardAction Action { get; set; }
    public List<ShortcutBarItem> Links { get; set; } = [];
    public override string ToString() => Name;
}

public sealed class AuxiliaryTaskbarConfig
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = "Barra auxiliar";
    public bool IsEnabled { get; set; } = true;
    public string Monitor { get; set; } = "";
    public ShortcutBarEdge Edge { get; set; } = ShortcutBarEdge.Top;
    public ShortcutBarAlignment Alignment { get; set; } = ShortcutBarAlignment.Center;
    public AuxiliaryTaskbarPopupAlignment PopupAlignment { get; set; }
    public int LengthPercent { get; set; } = 100;
    public int Thickness { get; set; } = 42;
    public int IconSize { get; set; } = 18;
    public int FontSize { get; set; } = 10;
    public int MenuWidth { get; set; } = 330;
    public int MenuHeight { get; set; } = 440;
    public int MenuChartLineWidth { get; set; } = 3;
    public int OpacityPercent { get; set; } = 96;
    public bool TopMost { get; set; } = true;
    public bool OpenMenusOnHover { get; set; } = true;
    public bool ReserveWorkArea { get; set; }
    public bool ShowLabels { get; set; } = true;
    public bool DiscoverGames { get; set; } = true;
    public string Background { get; set; } = "#202225";
    public string Foreground { get; set; } = "#F1F2F3";
    public string? IconColor { get; set; }
    public string Accent { get; set; } = "#78BE72";
    public int GlassStyle { get; set; }
    public int GlassBlur { get; set; } = 40;
    public string GlassTint { get; set; } = "#10141A";
    public string? BorderColor { get; set; }
    public AuxiliaryTaskbarEffects Effects { get; set; } = new();
    public List<AuxiliaryTaskbarItem> Items { get; set; } = [];

    public override string ToString() => Name;
}
