namespace Master.Models;

public sealed class GameHudSettings
{
    public Keys EditShortcut { get; set; } = Keys.Insert;
    public bool ShowOverlay { get; set; } = true;
    public bool ReadWireView { get; set; }
    public string[] HiddenMetrics { get; set; } = [];
    public int Width { get; set; } = 370;
    public int Height { get; set; } = 780;
    public int? Left { get; set; }
    public int? Top { get; set; }
    public string? WatchExecutable { get; set; }
    public GameHudAppearance Appearance { get; set; } = new();
    public Master.Services.GameAnalysisRequirements Analysis { get; set; } = new();

    internal GameHudSettings Copy()
    {
        var copy = (GameHudSettings)MemberwiseClone();
        copy.HiddenMetrics = HiddenMetrics?.ToArray() ?? [];
        copy.Appearance = (Appearance ?? new()).Copy();
        return copy;
    }
}

public sealed class GameHudAppearance
{
    public string Background { get; set; } = "#0B0F19";
    public string Labels { get; set; } = "#A2B2C2";
    public string? FpsHighlight { get; set; }
    public string FontFamily { get; set; } = "Consolas";
    public bool Bold { get; set; } = true;
    public int BackgroundOpacity { get; set; } = 94;
    public Dictionary<string, string> GroupColors { get; set; } = new();

    internal GameHudAppearance Copy() => new()
    {
        Background = Background, Labels = Labels, FpsHighlight = FpsHighlight, FontFamily = FontFamily, Bold = Bold,
        BackgroundOpacity = BackgroundOpacity, GroupColors = new(GroupColors ?? [])
    };
}
