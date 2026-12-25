namespace Master.Models;

public enum DesktopCardAction
{
    Shortcut, Volume, Mute, MicrophoneMute, Wifi, Bluetooth, Brightness,
    PlayPause, PreviousTrack, NextTrack, AirplaneMode, MobileHotspot, Vpn, Network,
    Sound, SoundMixer, AudioDevices, Display, Project, Cast, NightLight,
    EnergySaver, BalancedPower, PerformancePower, Battery, Accessibility,
    LiveCaptions, CaptionSettings, Magnifier, Narrator, OnScreenKeyboard, ColorFilters,
    QuickSettings, Focus, Notifications, Clipboard, Screenshot, TaskManager, Lock,
    Settings, InstalledApps, Storage, WindowsUpdate, Devices, MicrophonePrivacy,
    CameraPrivacy, DefaultApps, Personalization, ClockSettings
}

public sealed class DesktopCardConfig
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public DesktopCardAction Action { get; set; }
    public bool Enabled { get; set; } = true;
    public ShortcutBarItem Shortcut { get; set; } = new();
    public HudWidgetConfig Appearance { get; set; } = new()
    {
        Title = "Card",
        IsTopMost = false,
        Width = 144,
        Height = 116,
        ShowBorder = true,
        BorderColorHex = "#6D6E70",
        BorderOpacity = 160,
        BorderCornerRadius = 16,
        BackgroundColorHex = "#27282B",
        AreaOpacity = 165,
        EnableGlassEffect = true,
        GlassEffectType = 4,
        GlassBlurLevel = 32
    };

    public override string ToString() => Appearance.Title;
}
