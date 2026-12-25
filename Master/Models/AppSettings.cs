using System;
using System.Collections.Generic;

namespace Master.Models
{
    public sealed class PanelThemeColors
    {
        public string? Form { get; set; }
        public string? Button { get; set; }
        public string? Accent { get; set; }
        public string? Text { get; set; }
        public string? Icon { get; set; }
        public string? Scrollbar { get; set; }

        internal PanelThemeColors Copy() => (PanelThemeColors)MemberwiseClone();
    }

    public class AppSettings
    {
        // Visual
        public int DayNight { get; set; } = 1; // 0 = Day/Claro, 1 = Night/Escuro
        public string ThemeMode { get; set; } = "Dark"; // "Dark", "Light", "System"
        public string BorderColorHex { get; set; } = "#00FF00";
        public string BackgroundColorHex { get; set; } = "#282828";
        public PanelThemeColors DarkPanelColors { get; set; } = new();
        public PanelThemeColors LightPanelColors { get; set; } = new();
        public int BorderSize { get; set; } = 1;
        public int BorderRadius { get; set; } = 1;
        public float Opacity { get; set; } = 0.5f;
        public float SystemOpacity { get; set; } = 1.0f;
        public bool TopLeft { get; set; } = false;
        public bool TopRight { get; set; } = false;
        public bool BottomLeft { get; set; } = false;
        public bool BottomRight { get; set; } = false;

        // Geral
        public bool StartWithWindows { get; set; } = false;
        public bool KeepWidgetsOnShowDesktop { get; set; }
        public string Language { get; set; } = "Portugues-BR";
        public bool MuteNotifications { get; set; } = false;
        public string ActiveProfileId { get; set; } = "";

        // Color Picker
        public bool ColorPickerRgbMode { get; set; } = true;
        public string ColorPickerLastColor { get; set; } = "#075586";
        public string HotkeyColorPicker { get; set; } = "Ctrl + X";
        public List<string> ColorPickerHistory { get; set; } = new List<string>
        {
            "#F3F1F2",
            "#2F2025",
            "#75293B",
            "#075586"
        };

        // Screen Recorder & Hotkeys
        public string HotkeyRec { get; set; } = "Alt + R";
        public string HotkeyPause { get; set; } = "Alt + P";
        public string HotkeyStop { get; set; } = "Alt + S";
        public string HotkeyAlwaysOnTop { get; set; } = "Alt + T";
        public bool ShowRecordingHud { get; set; } = true;
        public bool EnableMouseRadar { get; set; } = true;
        public bool ShowPreviewWindow { get; set; } = true;

        // Detalhes da Gravação de Tela (Preset)
        public string RecorderOutputFolder { get; set; } = "";
        public string RecorderCaptureSource { get; set; } = "Tela Principal";
        public string RecorderResolutionPreset { get; set; } = "Nativa da Fonte (Auto)";
        public string RecorderQuality { get; set; } = "75% - Alta (Motion JPEG)";
        public bool RecorderEnableLoopback { get; set; } = true;
        public string RecorderMicDevice { get; set; } = "";
        public string? RecorderMicId { get; set; }
        public bool RecorderSeparateAudio { get; set; } = false;
        public bool RecorderEmbedAudio { get; set; } = true;
        public bool RecorderSplitProcessAudio { get; set; }
        public string RecorderAudioProcessName { get; set; } = "";
        public bool RecorderHideTaskbar { get; set; } = false;
        public bool RecorderCaptureCursor { get; set; } = true;

        public GameHudSettings GameHud { get; set; } = new();
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public MediaWidgetSettings? MediaWidget { get; set; }

        // Desktop HUD Widgets (Monitores de Desempenho Flutuantes)
        public List<HudWidgetConfig> HudWidgets { get; set; } = new();

        public List<ShortcutBarConfig> ShortcutBars { get; set; } = new();

        public List<AuxiliaryTaskbarConfig> AuxiliaryTaskbars { get; set; } = new();

        public List<DesktopCardConfig> DesktopCards { get; set; } = new();

        public AppSettings Clone()
        {
            var clone = (AppSettings)this.MemberwiseClone();
            clone.DarkPanelColors = DarkPanelColors.Copy();
            clone.GameHud = (GameHud ?? new GameHudSettings()).Copy();
            clone.MediaWidget = MediaWidget?.Copy();
            clone.LightPanelColors = LightPanelColors.Copy();
            clone.ColorPickerHistory = new List<string>(this.ColorPickerHistory);
            clone.HudWidgets = System.Text.Json.JsonSerializer.Deserialize<List<HudWidgetConfig>>(
                System.Text.Json.JsonSerializer.Serialize(HudWidgets))!;
            clone.ShortcutBars = System.Text.Json.JsonSerializer.Deserialize<List<ShortcutBarConfig>>(
                System.Text.Json.JsonSerializer.Serialize(ShortcutBars))!;
            clone.AuxiliaryTaskbars = System.Text.Json.JsonSerializer.Deserialize<List<AuxiliaryTaskbarConfig>>(
                System.Text.Json.JsonSerializer.Serialize(AuxiliaryTaskbars))!;
            clone.DesktopCards = System.Text.Json.JsonSerializer.Deserialize<List<DesktopCardConfig>>(
                System.Text.Json.JsonSerializer.Serialize(DesktopCards))!;
            return clone;
        }
    }
}
