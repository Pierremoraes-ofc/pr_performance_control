using System;
using System.Collections.Generic;

namespace Master.Models
{
    public class AppSettings
    {
        // Visual
        public int DayNight { get; set; } = 1; // 0 = Day/Claro, 1 = Night/Escuro
        public string ThemeMode { get; set; } = "Dark"; // "Dark", "Light", "System"
        public string BorderColorHex { get; set; } = "#00FF00";
        public string BackgroundColorHex { get; set; } = "#282828";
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
        public string Language { get; set; } = "Portugues-BR";
        public bool MuteNotifications { get; set; } = false;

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
        public bool RecorderSeparateAudio { get; set; } = false;
        public bool RecorderHideTaskbar { get; set; } = false;
        public bool RecorderCaptureCursor { get; set; } = true;

        // Desktop HUD Widgets (Monitores de Desempenho Flutuantes)
        public List<HudWidgetConfig> HudWidgets { get; set; } = new();

        public AppSettings Clone()
        {
            var clone = (AppSettings)this.MemberwiseClone();
            clone.ColorPickerHistory = new List<string>(this.ColorPickerHistory);
            clone.HudWidgets = new List<HudWidgetConfig>(this.HudWidgets);
            return clone;
        }
    }
}
