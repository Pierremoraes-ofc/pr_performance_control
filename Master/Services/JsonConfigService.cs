using System;
using System.IO;
using System.Text.Json;
using Master.Models;

namespace Master.Services
{
    public static class JsonConfigService
    {
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        private static readonly string SettingsPath = Path.Combine(AppPaths.Preferences, "settings.json");

        public static AppSettings Settings { get; private set; } = new AppSettings();

        public static void LoadAll()
        {
            AppPaths.EnsureDirectories();
            LoadSettings();
            ProfileManagerService.LoadProfiles();
        }

        public static void ApplyExternalSettings(AppSettings newSettings)
        {
            if (newSettings != null)
            {
                Settings = newSettings;
                Master.biblioteca.MasterBorderSize = Settings.BorderSize;
                Master.biblioteca.MasterBorderRadius = Settings.BorderRadius;
                Master.biblioteca.MasterOpacity = Settings.Opacity;
                Master.biblioteca.SystemOpacity = Settings.SystemOpacity;
                Master.biblioteca.DayNight = Settings.DayNight;
                Master.biblioteca.MasterTopLeft = Settings.TopLeft;
                Master.biblioteca.MasterTopRight = Settings.TopRight;
                Master.biblioteca.MasterBottomLeft = Settings.BottomLeft;
                Master.biblioteca.MasterBottomRight = Settings.BottomRight;

                try
                {
                    Master.biblioteca.borderColor = System.Drawing.ColorTranslator.FromHtml(Settings.BorderColorHex);
                    Master.biblioteca.BackgroundColor = System.Drawing.ColorTranslator.FromHtml(Settings.BackgroundColorHex);
                }
                catch { }
            }
        }

        public static void LoadSettings()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    string json = File.ReadAllText(SettingsPath);
                    var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                    if (loaded != null) Settings = loaded;
                }
                else
                {
                    SaveSettings();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[JsonConfigService] Erro ao carregar settings: {ex.Message}");
            }
        }

        public static void SaveSettings()
        {
            try
            {
                AppPaths.EnsureDirectories();
                string json = JsonSerializer.Serialize(Settings, JsonOptions);
                File.WriteAllText(SettingsPath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[JsonConfigService] Erro ao salvar settings: {ex.Message}");
            }
        }
    }
}
