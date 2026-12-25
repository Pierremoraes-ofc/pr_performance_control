using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Master.Models;

namespace Master.Services
{
    public static class ProfileManagerService
    {
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        private static readonly string ProfilesPath = Path.Combine(AppPaths.Preferences, "profiles.json");

        public static List<UserProfile> Profiles { get; private set; } = new List<UserProfile>();
        public static string ActiveProfileId { get; set; } = "";

        public static event Action? OnProfilesChanged;
        public static event Action<UserProfile>? OnProfileApplied;

        public static void LoadProfiles()
        {
            try
            {
                AppPaths.EnsureDirectories();
                if (File.Exists(ProfilesPath))
                {
                    string json = File.ReadAllText(ProfilesPath);
                    var list = JsonSerializer.Deserialize<List<UserProfile>>(json, JsonOptions);
                    if (list != null && list.Count > 0)
                    {
                        Profiles = list;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ProfileManager] Erro ao carregar perfis: {ex.Message}");
            }

            if (Profiles.Count == 0)
            {
                SeedDefaultProfiles();
                SaveProfiles();
            }

            string savedId = JsonConfigService.Settings.ActiveProfileId;
            ActiveProfileId = Profiles.Any(profile => profile.Id == savedId) ? savedId : Profiles[0].Id;
        }

        private static void SeedDefaultProfiles()
        {
            Profiles.Clear();

            // 1. Perfil Padrão (Uso Geral)
            var p1 = new UserProfile
            {
                Id = "profile_default",
                Name = "Perfil 1 - Padrão",
                Description = "Configuração balanceada para uso diário, gravação de tela e tutoriais com cursor e áudio padrão.",
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now,
                Settings = JsonConfigService.Settings.Clone()
            };
            p1.Settings.RecorderCaptureSource = "Tela Principal";
            p1.Settings.RecorderResolutionPreset = "1080p Full HD (1920x1080)";
            p1.Settings.RecorderQuality = "75% - Alta (Motion JPEG)";
            p1.Settings.RecorderEnableLoopback = true;
            p1.Settings.RecorderSeparateAudio = false;
            p1.Settings.RecorderCaptureCursor = true;
            p1.Settings.EnableMouseRadar = true;
            p1.Settings.ShowRecordingHud = true;
            p1.Settings.MuteNotifications = false;

            // 2. Perfil Gameplay / Transmissão
            var p2 = new UserProfile
            {
                Id = "profile_gameplay",
                Name = "Perfil 2 - Gameplay / Transmissão",
                Description = "Otimizado para jogos (DirectX 11/12, Vulkan), captura de tela e áudio do jogo sem interrupções e com notificações silenciadas.",
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now,
                Settings = JsonConfigService.Settings.Clone()
            };
            p2.Settings.RecorderCaptureSource = "Janela / Jogo Específico";
            p2.Settings.RecorderResolutionPreset = "1080p Full HD (1920x1080)";
            p2.Settings.RecorderQuality = "100% - Máxima (Motion JPEG)";
            p2.Settings.RecorderEnableLoopback = true;
            p2.Settings.RecorderSeparateAudio = false;
            p2.Settings.RecorderCaptureCursor = true;
            p2.Settings.EnableMouseRadar = false;
            p2.Settings.ShowRecordingHud = true;
            p2.Settings.MuteNotifications = true;

            // 3. Perfil Alta Resolução / 2K & 4K Clean
            var p3 = new UserProfile
            {
                Id = "profile_cleancapture",
                Name = "Perfil 3 - Apresentação & 4K Clean",
                Description = "Gravação de altíssima fidelidade sem cursor e sem HUD na tela, ideal para apresentações e vídeos institucionais.",
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now,
                Settings = JsonConfigService.Settings.Clone()
            };
            p3.Settings.RecorderCaptureSource = "Tela Principal";
            p3.Settings.RecorderResolutionPreset = "Nativa da Fonte (Auto)";
            p3.Settings.RecorderQuality = "100% - Máxima (Motion JPEG)";
            p3.Settings.RecorderEnableLoopback = true;
            p3.Settings.RecorderSeparateAudio = true;
            p3.Settings.RecorderCaptureCursor = false;
            p3.Settings.EnableMouseRadar = false;
            p3.Settings.ShowRecordingHud = false;
            p3.Settings.MuteNotifications = true;

            Profiles.Add(p1);
            Profiles.Add(p2);
            Profiles.Add(p3);
        }

        public static void SaveProfiles()
        {
            try
            {
                AppPaths.EnsureDirectories();
                string json = JsonSerializer.Serialize(Profiles, JsonOptions);
                File.WriteAllText(ProfilesPath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ProfileManager] Erro ao salvar perfis: {ex.Message}");
            }
        }

        public static UserProfile? GetActiveProfile()
        {
            return Profiles.FirstOrDefault(p => p.Id == ActiveProfileId) ?? Profiles.FirstOrDefault();
        }

        public static bool ApplyProfile(string profileId)
        {
            var profile = Profiles.FirstOrDefault(p => p.Id == profileId);
            if (profile == null) return false;

            ActiveProfileId = profile.Id;
            var settings = profile.Settings.Clone();
            settings.StartWithWindows = JsonConfigService.Settings.StartWithWindows;
            settings.KeepWidgetsOnShowDesktop = JsonConfigService.Settings.KeepWidgetsOnShowDesktop;
            settings.ActiveProfileId = profile.Id;
            JsonConfigService.ApplyExternalSettings(settings);
            JsonConfigService.SaveSettings();

            OnProfileApplied?.Invoke(profile);
            return true;
        }

        public static void SaveCurrentToActiveProfile()
        {
            var active = GetActiveProfile();
            if (active != null)
            {
                active.Settings = JsonConfigService.Settings.Clone();
                active.UpdatedAt = DateTime.Now;
                SaveProfiles();
                OnProfilesChanged?.Invoke();
            }
        }

        public static UserProfile CreateProfile(string name, string description = "")
        {
            var newProfile = new UserProfile
            {
                Id = Guid.NewGuid().ToString(),
                Name = string.IsNullOrWhiteSpace(name) ? $"Perfil {Profiles.Count + 1}" : name.Trim(),
                Description = description,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now,
                Settings = JsonConfigService.Settings.Clone()
            };

            Profiles.Add(newProfile);
            SaveProfiles();
            OnProfilesChanged?.Invoke();
            return newProfile;
        }

        public static UserProfile? DuplicateProfile(string profileId, string newName)
        {
            var source = Profiles.FirstOrDefault(p => p.Id == profileId);
            if (source == null) return null;

            var copy = new UserProfile
            {
                Id = Guid.NewGuid().ToString(),
                Name = string.IsNullOrWhiteSpace(newName) ? $"{source.Name} (Cópia)" : newName.Trim(),
                Description = source.Description,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now,
                Settings = source.Settings.Clone()
            };

            Profiles.Add(copy);
            SaveProfiles();
            OnProfilesChanged?.Invoke();
            return copy;
        }

        public static bool DeleteProfile(string profileId)
        {
            if (Profiles.Count <= 1) return false;

            var target = Profiles.FirstOrDefault(p => p.Id == profileId);
            if (target == null) return false;

            Profiles.Remove(target);
            if (ActiveProfileId == profileId)
            {
                ActiveProfileId = Profiles[0].Id;
                ApplyProfile(ActiveProfileId);
            }
            SaveProfiles();
            OnProfilesChanged?.Invoke();
            return true;
        }
    }
}
