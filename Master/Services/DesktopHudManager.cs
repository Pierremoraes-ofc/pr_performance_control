using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using Master.Forms;
using Master.Models;

namespace Master.Services
{
    public static partial class DesktopHudManager
    {
        private static readonly List<DesktopHudWidgetForm> _openForms = new();
        private static readonly string[] Palette = new[]
        {
            "#00E5FF", // Ciano Neon
            "#00E676", // Verde Limão
            "#FFD600", // Amarelo Vivo
            "#FF3D00", // Laranja Fogo
            "#E040FB", // Magenta
            "#7C4DFF", // Roxo Elétrico
            "#2979FF", // Azul Claro
            "#FF6E40", // Coral
            "#1DE9B6", // Turquesa
            "#F50057", // Rosa Choque
            "#76FF03", // Verde Elétrico
            "#FF9100", // Âmbar
            "#651FFF", // Índigo Profundo
            "#00B0FF", // Azul Celeste
            "#FF1744", // Vermelho Carmesim
            "#C6FF00"  // Lima Claro
        };

        public static IReadOnlyList<DesktopHudWidgetForm> OpenForms => _openForms;

        static DesktopHudManager()
        {
            Master.Services.Hardware.SystemInfoService.OnSnapshotReady += () =>
            {
                InvalidateAll();
            };
        }

        public static void Initialize()
        {
            Master.Services.Hardware.SystemInfoService.EnsurePreloading();
            SyncOpenWidgets();
        }

        public static void InvalidateAll()
        {
            for (int i = 0; i < _openForms.Count; i++)
            {
                try
                {
                    var form = _openForms[i];
                    if (form != null && !form.IsDisposed && form.IsHandleCreated)
                    {
                        if (form.InvokeRequired)
                            form.BeginInvoke(new Action(() => form.Invalidate()));
                        else
                            form.Invalidate();
                    }
                }
                catch { }
            }
        }

        public static void SyncOpenWidgets()
        {
            MigrateMediaWidget();
            // Fecha formulários que não estão mais na lista ou foram desativados
            for (int i = _openForms.Count - 1; i >= 0; i--)
            {
                var form = _openForms[i];
                var config = JsonConfigService.Settings.HudWidgets.FirstOrDefault(w => w.Id == form.Config.Id);
                if (config == null || !config.IsEnabled)
                {
                    form.Close();
                    form.Dispose();
                    _openForms.RemoveAt(i);
                    _selectedWidgetIds.Remove(form.Config.Id);
                }
            }

            // Abre formulários ativos ou sincroniza propriedades nos já abertos
            foreach (var cfg in JsonConfigService.Settings.HudWidgets)
            {
                if (cfg.IsEnabled)
                {
                    var existing = _openForms.FirstOrDefault(f => f.Config.Id == cfg.Id);
                    if (existing == null)
                    {
                        var newForm = new DesktopHudWidgetForm(cfg);
                        newForm.Show();
                        _openForms.Add(newForm);
                    }
                    else if (!ReferenceEquals(existing.Config, cfg))
                    {
                        existing.ApplyConfig(cfg);
                    }
                }
            }
            ApplyWidgetLayers();
        }

        private static void CreateDefaultWidgets()
        {
            int startX = 30;
            int startY = 60;
            int gapY = 95;

            // 1. CPU Total
            var wCpu = new HudWidgetConfig
            {
                Id = Guid.NewGuid().ToString(),
                Title = "CPU Total",
                Category = "CPU",
                X = startX,
                Y = startY,
                Width = 200,
                Height = 85,
                Series = new List<HudSeriesConfig>
                {
                    new() { SensorId = "cpu_total", Label = "Uso", ColorHex = "#00E5FF", MaxValue = 100f }
                }
            };
            JsonConfigService.Settings.HudWidgets.Add(wCpu);

            // 2. RAM
            var wRam = new HudWidgetConfig
            {
                Id = Guid.NewGuid().ToString(),
                Title = "Memória RAM",
                Category = "RAM",
                X = startX,
                Y = startY + gapY,
                Width = 200,
                Height = 85,
                Series = new List<HudSeriesConfig>
                {
                    new() { SensorId = "ram_usage_percent", Label = "RAM", ColorHex = "#00E676", MaxValue = 100f }
                }
            };
            JsonConfigService.Settings.HudWidgets.Add(wRam);

            // 3. GPU
            var wGpu = new HudWidgetConfig
            {
                Id = Guid.NewGuid().ToString(),
                Title = "GPU 3D",
                Category = "GPU",
                X = startX,
                Y = startY + (gapY * 2),
                Width = 200,
                Height = 85,
                Series = new List<HudSeriesConfig>
                {
                    new() { SensorId = "gpu_usage", Label = "GPU", ColorHex = "#FF3D00", MaxValue = 100f }
                }
            };
            JsonConfigService.Settings.HudWidgets.Add(wGpu);

            JsonConfigService.SaveSettings();
        }

        public static void AddOrActivateWidget(HudWidgetConfig widget)
        {
            var existing = JsonConfigService.Settings.HudWidgets.FirstOrDefault(w => w.Title == widget.Title && w.Category == widget.Category);
            if (existing != null && !existing.IsEnabled)
            {
                existing.IsEnabled = true;
            }
            else
            {
                if (existing != null && existing.IsEnabled)
                {
                    string baseTitle = widget.Title;
                    string uniqueTitle = baseTitle;
                    int suffix = 2;
                    while (JsonConfigService.Settings.HudWidgets.Any(w => string.Equals(w.Title, uniqueTitle, StringComparison.OrdinalIgnoreCase)))
                    {
                        uniqueTitle = $"{baseTitle} ({suffix++})";
                    }
                    widget.Title = uniqueTitle;
                }
                widget.IsEnabled = true;
                JsonConfigService.Settings.HudWidgets.Add(widget);
            }
        }

        #region PRESETS INTELIGENTES DE CPU

        public static void ApplyCpuPresetTotalAndService()
        {
            var w = new HudWidgetConfig
            {
                Title = "CPU Total + Serviço",
                Category = "CPU",
                X = 40,
                Y = 60,
                Width = 230,
                Height = 90,
                Series = new List<HudSeriesConfig>
                {
                    new() { SensorId = "cpu_total", Label = "Total", ColorHex = "#00E5FF", MaxValue = 100f },
                    new() { SensorId = "cpu_service", Label = "Serviço", ColorHex = "#FFD600", MaxValue = 100f }
                }
            };
            AddOrActivateWidget(w);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void ApplyCpuPresetSingle()
        {
            var w = new HudWidgetConfig
            {
                Title = "CPU Total",
                Category = "CPU",
                X = 40,
                Y = 60,
                Width = 210,
                Height = 90,
                Series = new List<HudSeriesConfig>
                {
                    new() { SensorId = "cpu_total", Label = "Total", ColorHex = "#00E5FF", MaxValue = 100f }
                }
            };
            AddOrActivateWidget(w);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void ApplyCpuPresetTotalOnly()
        {
            ApplyCpuPresetSingle();
        }

        public static void ApplyCpuPresetServiceOnly()
        {
            var w = new HudWidgetConfig
            {
                Title = "Uso da CPU de Serviço",
                Category = "CPU",
                X = 40,
                Y = 60,
                Width = 220,
                Height = 90,
                Series = new List<HudSeriesConfig>
                {
                    new() { SensorId = "cpu_service", Label = "Serviço", ColorHex = "#FFD600", MaxValue = 100f }
                }
            };
            AddOrActivateWidget(w);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void ApplyCpuPresetDivided(int numberOfGraphs)
        {
            int totalCores = HardwareMonitorService.Instance.ProcessorCount;
            if (numberOfGraphs < 1) numberOfGraphs = 1;
            if (numberOfGraphs > totalCores) numberOfGraphs = totalCores;

            int startX = 40;
            int startY = 60;
            int spacingY = 95;

            for (int g = 0; g < numberOfGraphs; g++)
            {
                int startCore = g * totalCores / numberOfGraphs;
                int endCore = ((g + 1) * totalCores / numberOfGraphs) - 1;
                if (endCore < startCore) endCore = startCore;
                if (endCore >= totalCores) endCore = totalCores - 1;

                string title = (startCore == endCore)
                    ? $"CPU (Core {startCore})"
                    : $"CPU (Cores {startCore}-{endCore})";

                var widget = new HudWidgetConfig
                {
                    Title = title,
                    Category = "CPU",
                    X = startX,
                    Y = startY + (g * spacingY),
                    Width = 230,
                    Height = 90,
                    Series = new List<HudSeriesConfig>()
                };

                for (int c = startCore; c <= endCore; c++)
                {
                    string color = Palette[(c - startCore) % Palette.Length];
                    widget.Series.Add(new HudSeriesConfig
                    {
                        SensorId = $"cpu_core_{c}",
                        Label = $"C{c}",
                        ColorHex = color,
                        MaxValue = 100f
                    });
                }

                AddOrActivateWidget(widget);
            }

            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void ApplyCpuPresetGroups(int coresPerGroup = 4)
        {
            int totalCores = HardwareMonitorService.Instance.ProcessorCount;
            int groups = (int)Math.Ceiling((double)totalCores / coresPerGroup);
            ApplyCpuPresetDivided(groups);
        }

        public static void ApplyCpuPresetAllInOne()
        {
            int totalCores = HardwareMonitorService.Instance.ProcessorCount;
            var widget = new HudWidgetConfig
            {
                Title = $"CPU ({totalCores} Núcleos Mesclados)",
                Category = "CPU",
                X = 40,
                Y = 60,
                Width = 280,
                Height = 110,
                Series = new List<HudSeriesConfig>()
            };

            for (int c = 0; c < totalCores; c++)
            {
                string color = Palette[c % Palette.Length];
                widget.Series.Add(new HudSeriesConfig
                {
                    SensorId = $"cpu_core_{c}",
                    Label = $"C{c}",
                    ColorHex = color,
                    MaxValue = 100f
                });
            }

            AddOrActivateWidget(widget);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void ApplyCpuPresetIndividual()
        {
            int totalCores = HardwareMonitorService.Instance.ProcessorCount;
            ApplyCpuPresetDivided(totalCores);
        }

        public static void CreateCustomWidget(string title, string category, List<string> sensorIds, HudGraphStyle? preferredStyle = null)
        {
            if (sensorIds == null || sensorIds.Count == 0) return;

            int existingCount = JsonConfigService.Settings.HudWidgets.Count(w => string.Equals(w.Category, category, StringComparison.OrdinalIgnoreCase));
            int startX = 40 + (existingCount * 15);
            int startY = 60 + (existingCount * 30);

            bool isConky = preferredStyle == HudGraphStyle.TextTableConky || 
                           (preferredStyle == null && string.Equals(category, "MOTHERBOARD", StringComparison.OrdinalIgnoreCase)) ||
                           (preferredStyle == null && sensorIds.Any(id => id.StartsWith("mobo_") || id.Contains("_spec_") || id.EndsWith("[Texto]")));

            int calcW = isConky ? 270 : Math.Max(210, 180 + sensorIds.Count * 7);
            int calcH = isConky ? Math.Max(120, 36 + sensorIds.Count * 22) : 90;

            string baseTitle = string.IsNullOrWhiteSpace(title) ? $"{category} Custom" : title.Trim();
            string uniqueTitle = baseTitle;
            int suffix = 2;
            while (JsonConfigService.Settings.HudWidgets.Any(w => string.Equals(w.Title, uniqueTitle, StringComparison.OrdinalIgnoreCase)))
            {
                uniqueTitle = $"{baseTitle} ({suffix++})";
            }

            var widget = new HudWidgetConfig
            {
                Title = uniqueTitle,
                Category = category,
                X = startX,
                Y = startY,
                Width = calcW,
                Height = calcH,
                GraphStyle = preferredStyle ?? (isConky ? HudGraphStyle.TextTableConky : HudGraphStyle.AreaGradient),
                Series = new List<HudSeriesConfig>()
            };

            if (string.Equals(category, "EXTRAS", StringComparison.OrdinalIgnoreCase))
            {
                if (sensorIds.Contains("extras_ascii_logo"))
                {
                    widget.GraphStyle = HudGraphStyle.AsciiLogoNeofetch;
                    widget.Width = 380;
                    widget.Height = 290;
                }
                else if (sensorIds.Contains("extras_notes"))
                {
                    widget.GraphStyle = HudGraphStyle.NotesCheatSheet;
                    widget.Width = 270;
                    widget.Height = 185;
                }
                else if (sensorIds.Contains("extras_calendar"))
                {
                    widget.GraphStyle = HudGraphStyle.CalendarMonth;
                    widget.Width = 240;
                    widget.Height = 210;
                }
                else if (sensorIds.Contains("extras_weather"))
                {
                    widget.GraphStyle = HudGraphStyle.WeatherForecast;
                    widget.Width = 260;
                    widget.Height = 110;
                }
                else
                {
                    widget.GraphStyle = HudGraphStyle.DateTimeDigital;
                    widget.DateTimeShowTime = sensorIds.Contains("extras_time");
                    widget.DateTimeShowDayOfWeek = sensorIds.Contains("extras_dayofweek");
                    widget.DateTimeShowDate = sensorIds.Contains("extras_date");

                    if (!widget.DateTimeShowTime && !widget.DateTimeShowDayOfWeek && !widget.DateTimeShowDate)
                    {
                        widget.DateTimeShowTime = true;
                        widget.DateTimeShowDayOfWeek = true;
                        widget.DateTimeShowDate = true;
                    }

                    int lineCount = (widget.DateTimeShowTime ? 1 : 0) + (widget.DateTimeShowDayOfWeek ? 1 : 0) + (widget.DateTimeShowDate ? 1 : 0);
                    if (lineCount == 1) { widget.Width = 190; widget.Height = 65; }
                    else if (lineCount == 2) { widget.Width = 220; widget.Height = 85; }
                    else { widget.Width = 240; widget.Height = 95; }
                }
            }

            for (int i = 0; i < sensorIds.Count; i++)
            {
                string sId = sensorIds[i];
                string label = ResolveSensorLabel(sId);
                string color = Palette[i % Palette.Length];
                var reg = HardwareMonitorService.Instance.RegisteredSensors.FirstOrDefault(s => s.Id == sId);
                float maxVal = reg?.MaxScale ?? 100f;

                widget.Series.Add(new HudSeriesConfig
                {
                    SensorId = sId,
                    Label = label,
                    ColorHex = color,
                    MaxValue = maxVal
                });
            }

            AddOrActivateWidget(widget);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void CreateIndividualWidgetsForSensors(string category, List<string> sensorIds)
        {
            if (sensorIds == null || sensorIds.Count == 0) return;

            int existingCount = JsonConfigService.Settings.HudWidgets.Count(w => string.Equals(w.Category, category, StringComparison.OrdinalIgnoreCase));
            int startX = 40;
            int startY = 60 + (existingCount * 30);
            int spacingY = 95;

            if (string.Equals(category, "EXTRAS", StringComparison.OrdinalIgnoreCase))
            {
                for (int i = 0; i < sensorIds.Count; i++)
                {
                    string sId = sensorIds[i];
                    string label = ResolveSensorLabel(sId);
                    string color = Palette[i % Palette.Length];

                    string baseTitle = label;
                    string uniqueTitle = baseTitle;
                    int suffix = 2;
                    while (JsonConfigService.Settings.HudWidgets.Any(w => string.Equals(w.Title, uniqueTitle, StringComparison.OrdinalIgnoreCase)))
                    {
                        uniqueTitle = $"{baseTitle} ({suffix++})";
                    }

                    var indWidget = new HudWidgetConfig
                    {
                        Title = uniqueTitle,
                        Category = category,
                        X = startX,
                        Y = startY + (i * spacingY),
                        Series = new List<HudSeriesConfig>
                        {
                            new()
                            {
                                SensorId = sId,
                                Label = label,
                                ColorHex = color,
                                MaxValue = 100f
                            }
                        }
                    };

                    if (sId == "extras_ascii_logo")
                    {
                        indWidget.GraphStyle = HudGraphStyle.AsciiLogoNeofetch;
                        indWidget.Width = 380;
                        indWidget.Height = 290;
                    }
                    else if (sId == "extras_notes")
                    {
                        indWidget.GraphStyle = HudGraphStyle.NotesCheatSheet;
                        indWidget.Width = 270;
                        indWidget.Height = 185;
                    }
                    else if (sId == "extras_calendar")
                    {
                        indWidget.GraphStyle = HudGraphStyle.CalendarMonth;
                        indWidget.Width = 240;
                        indWidget.Height = 210;
                    }
                    else if (sId == "extras_weather")
                    {
                        indWidget.GraphStyle = HudGraphStyle.WeatherForecast;
                        indWidget.Width = 260;
                        indWidget.Height = 110;
                    }
                    else if (sId == "extras_time")
                    {
                        indWidget.GraphStyle = HudGraphStyle.DateTimeDigital;
                        indWidget.DateTimeShowTime = true;
                        indWidget.DateTimeShowDayOfWeek = false;
                        indWidget.DateTimeShowDate = false;
                        indWidget.Width = 190;
                        indWidget.Height = 65;
                    }
                    else if (sId == "extras_dayofweek")
                    {
                        indWidget.GraphStyle = HudGraphStyle.DateTimeDigital;
                        indWidget.DateTimeShowTime = false;
                        indWidget.DateTimeShowDayOfWeek = true;
                        indWidget.DateTimeShowDate = false;
                        indWidget.Width = 190;
                        indWidget.Height = 55;
                    }
                    else if (sId == "extras_date")
                    {
                        indWidget.GraphStyle = HudGraphStyle.DateTimeDigital;
                        indWidget.DateTimeShowTime = false;
                        indWidget.DateTimeShowDayOfWeek = false;
                        indWidget.DateTimeShowDate = true;
                        indWidget.Width = 210;
                        indWidget.Height = 55;
                    }
                    else
                    {
                        indWidget.GraphStyle = HudGraphStyle.DateTimeDigital;
                        indWidget.Width = 220;
                        indWidget.Height = 85;
                    }

                    AddOrActivateWidget(indWidget);
                }

                JsonConfigService.SaveSettings();
                SyncOpenWidgets();
                return;
            }

            for (int i = 0; i < sensorIds.Count; i++)
            {
                string sId = sensorIds[i];
                string label = ResolveSensorLabel(sId);
                string color = Palette[i % Palette.Length];
                var reg = HardwareMonitorService.Instance.RegisteredSensors.FirstOrDefault(s => s.Id == sId);
                float maxVal = reg?.MaxScale ?? 100f;

                string baseTitle = $"{category} - {label}";
                string uniqueTitle = baseTitle;
                int suffix = 2;
                while (JsonConfigService.Settings.HudWidgets.Any(w => string.Equals(w.Title, uniqueTitle, StringComparison.OrdinalIgnoreCase)))
                {
                    uniqueTitle = $"{baseTitle} ({suffix++})";
                }

                var widget = new HudWidgetConfig
                {
                    Title = uniqueTitle,
                    Category = category,
                    X = startX,
                    Y = startY + (i * spacingY),
                    Width = 210,
                    Height = 90,
                    Series = new List<HudSeriesConfig>
                    {
                        new()
                        {
                            SensorId = sId,
                            Label = label,
                            ColorHex = color,
                            MaxValue = maxVal
                        }
                    }
                };

                AddOrActivateWidget(widget);
            }

            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        internal static float ResolveSensorScale(string sensorId) => HardwareMonitorService.Instance.RegisteredSensors
            .FirstOrDefault(sensor => sensor.Id == sensorId)?.MaxScale ?? 100f;

        public static string ResolveSensorLabel(string sensorId)
        {
            if (sensorId is "cpu_fan" or "mobo_fan_cpu") return "Ventoinha CPU";
            if (sensorId is "gpu_fan" or "gpu_fan_speed") return "Ventoinha GPU";
            if (sensorId == "mobo_fan_sys") return "Ventoinhas da placa-mãe";
            if (sensorId == "cpu_total") return "CPU Total";
            if (sensorId == "cpu_service") return "CPU Serviço";
            if (sensorId.StartsWith("cpu_core_") && int.TryParse(sensorId.Substring(9), out int coreNum))
                return $"C{coreNum}";
            if (sensorId == "ram_usage_percent") return "RAM Uso %";
            if (sensorId == "ram_used_gb") return "RAM (GB)";
            if (sensorId == "gpu_usage") return "GPU 3D Engine";
            if (sensorId == "net_ethernet_down") return "Eth Down";
            if (sensorId == "net_ethernet_up") return "Eth Up";
            if (sensorId == "net_wifi_down") return "Wi-Fi Down";
            if (sensorId == "net_wifi_up") return "Wi-Fi Up";

            // Discos & USB
            if (sensorId.StartsWith("disk_space_")) return $"{sensorId.Substring(11).ToUpperInvariant()}: Usado %";
            if (sensorId.StartsWith("disk_read_")) return $"{sensorId.Substring(10).ToUpperInvariant()}: Leitura";
            if (sensorId.StartsWith("disk_write_")) return $"{sensorId.Substring(11).ToUpperInvariant()}: Gravação";
            if (sensorId.StartsWith("usb_space_")) return $"USB {sensorId.Substring(10).ToUpperInvariant()}: Usado %";
            if (sensorId.StartsWith("usb_transfer_")) return $"USB {sensorId.Substring(13).ToUpperInvariant()}: Transf.";

            // Sensores de Placa-Mãe (Motherboard)
            if (sensorId == "mobo_manufacturer") return "Fabricante";
            if (sensorId == "mobo_model") return "Modelo Placa-Mãe";
            if (sensorId == "mobo_chipset") return "Chipset";
            if (sensorId == "mobo_southbridge") return "Southbridge";
            if (sensorId == "mobo_bios_version") return "Versão BIOS";
            if (sensorId == "mobo_bios_date") return "Data da BIOS";
            if (sensorId == "mobo_bios_brand") return "Marca BIOS";
            if (sensorId == "mobo_gpu_bus") return "Interface GPU";
            if (sensorId == "mobo_pcie_link") return "Link PCIe Atual";
            if (sensorId == "mobo_bus_specs") return "Barramento";

            // Informações de Texto CPU/RAM/GPU/OS
            if (sensorId == "cpu_spec_name") return "Processador";
            if (sensorId == "cpu_socket") return "Socket";
            if (sensorId == "cpu_cores_threads") return "Cores / Threads";
            if (sensorId == "cpu_clock") return "Clock Base";
            if (sensorId == "cpu_technology") return "Litografia";
            if (sensorId == "cpu_codename") return "Codinome";
            if (sensorId == "cpu_tdp") return "TDP";
            if (sensorId == "ram_type_channel") return "Tipo / Canal";
            if (sensorId == "ram_speed") return "Velocidade RAM";
            if (sensorId == "ram_slots") return "Módulos RAM";
            if (sensorId == "ram_size") return "Total Instalado";
            if (sensorId == "gpu_name") return "Placa de Vídeo";
            if (sensorId == "gpu_driver") return "Driver GPU";
            if (sensorId == "os_caption") return "Sistema Operacional";
            if (sensorId == "os_uptime") return "Tempo de Atividade";

            // Sensores EXTRAS
            if (sensorId == "extras_time") return "Hora";
            if (sensorId == "extras_dayofweek") return "Dia da Semana";
            if (sensorId == "extras_date") return "Data Completa";
            if (sensorId == "extras_calendar") return "Calendário Mensal";
            if (sensorId == "extras_weather") return "Previsão do Tempo";
            if (sensorId == "extras_ascii_logo") return "Logo PR Performance";
            if (sensorId == "extras_notes") return "Anotações e atalhos";

            var registered = HardwareMonitorService.Instance.RegisteredSensors.FirstOrDefault(s => s.Id == sensorId);
            return registered?.Name ?? sensorId;
        }

        #endregion

        #region PRESETS INTELIGENTES DE DISCOS

        public static void ApplyDiskPresetPrimaryAndSecondaryMerged()
        {
            var readyDrives = DriveInfo.GetDrives().Where(d => d.IsReady).ToList();
            if (readyDrives.Count == 0) return;

            int startX = 40;
            int startY = 60;

            // 1. Disco Primário (geralmente C:)
            var prim = readyDrives.FirstOrDefault(d => d.Name.StartsWith("C", StringComparison.OrdinalIgnoreCase)) ?? readyDrives[0];
            string primName = prim.Name.TrimEnd('\\').Replace(":", "");
            var wPrim = new HudWidgetConfig
            {
                Title = $"Disco Primário ({prim.Name})",
                Category = "Discos",
                X = startX,
                Y = startY,
                Width = 210,
                Height = 85,
                Series = new List<HudSeriesConfig>
                {
                    new() { SensorId = $"disk_space_{primName.ToLowerInvariant()}", Label = $"{prim.Name} Usado %", ColorHex = "#00E5FF", MaxValue = 100f },
                    new() { SensorId = $"disk_read_{primName.ToLowerInvariant()}", Label = "Leitura", ColorHex = "#00E676", MaxValue = 100f },
                    new() { SensorId = $"disk_write_{primName.ToLowerInvariant()}", Label = "Gravação", ColorHex = "#FF9100", MaxValue = 100f }
                }
            };
            AddOrActivateWidget(wPrim);

            // 2. Discos Secundários Mesclados (D:, E:, etc.)
            var secondaries = readyDrives.Where(d => d != prim).ToList();
            if (secondaries.Count > 0)
            {
                var wSec = new HudWidgetConfig
                {
                    Title = $"Discos Secundários ({string.Join(", ", secondaries.Select(d => d.Name.TrimEnd('\\')))})",
                    Category = "Discos",
                    X = startX,
                    Y = startY + 95,
                    Width = 230,
                    Height = 90,
                    Series = new List<HudSeriesConfig>()
                };

                int idx = 1;
                foreach (var sec in secondaries)
                {
                    string secName = sec.Name.TrimEnd('\\').Replace(":", "");
                    string color = Palette[idx % Palette.Length];
                    wSec.Series.Add(new HudSeriesConfig
                    {
                        SensorId = $"disk_space_{secName.ToLowerInvariant()}",
                        Label = $"{sec.Name} Usado %",
                        ColorHex = color,
                        MaxValue = 100f
                    });
                    idx++;
                }

                AddOrActivateWidget(wSec);
            }

            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void ApplyDiskPresetAllInOne()
        {
            var readyDrives = DriveInfo.GetDrives().Where(d => d.IsReady).ToList();
            var widget = new HudWidgetConfig
            {
                Title = "Todos os Discos Mesclados",
                Category = "Discos",
                X = 40,
                Y = 60,
                Width = 240,
                Height = 95,
                Series = new List<HudSeriesConfig>()
            };

            int idx = 0;
            foreach (var d in readyDrives)
            {
                string dName = d.Name.TrimEnd('\\').Replace(":", "");
                widget.Series.Add(new HudSeriesConfig
                {
                    SensorId = $"disk_space_{dName.ToLowerInvariant()}",
                    Label = $"{d.Name} Usado %",
                    ColorHex = Palette[idx % Palette.Length],
                    MaxValue = 100f
                });
                idx++;
            }

            AddOrActivateWidget(widget);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void ApplyDiskPresetIndividualDrive(string driveName)
        {
            string clean = driveName.TrimEnd('\\').Replace(":", "");
            string label = driveName.TrimEnd('\\');
            try
            {
                var dInfo = new DriveInfo(driveName);
                if (!string.IsNullOrWhiteSpace(dInfo.VolumeLabel))
                    label = $"{driveName.TrimEnd('\\')} [{dInfo.VolumeLabel}]";
            }
            catch { }

            var widget = new HudWidgetConfig
            {
                Title = $"Disco {label}",
                Category = "Discos",
                X = 40,
                Y = 60,
                Width = 220,
                Height = 85,
                Series = new List<HudSeriesConfig>
                {
                    new() { SensorId = $"disk_space_{clean.ToLowerInvariant()}", Label = $"Espaço Usado %", ColorHex = "#00E5FF", MaxValue = 100f },
                    new() { SensorId = $"disk_read_{clean.ToLowerInvariant()}", Label = $"Leitura", ColorHex = "#00E676", MaxValue = 100f },
                    new() { SensorId = $"disk_write_{clean.ToLowerInvariant()}", Label = $"Gravação", ColorHex = "#FF9100", MaxValue = 100f }
                }
            };
            AddOrActivateWidget(widget);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void ApplyDiskPresetAllIndividual()
        {
            var readyDrives = DriveInfo.GetDrives().Where(d => d.IsReady).ToList();
            foreach (var d in readyDrives)
            {
                ApplyDiskPresetIndividualDrive(d.Name);
            }
        }

        #endregion

        #region PRESETS INTELIGENTES DE USB

        public static void ApplyUsbPresetAllInOne()
        {
            var usbDrives = GetUsbDrives();
            if (usbDrives.Count == 0) return;

            var widget = new HudWidgetConfig
            {
                Title = "Monitor Geral USB (Todos Conectados)",
                Category = "USB",
                X = 40,
                Y = 60,
                Width = 240,
                Height = 95,
                Series = new List<HudSeriesConfig>()
            };

            int idx = 0;
            foreach (var d in usbDrives)
            {
                string dName = d.Name.TrimEnd('\\').Replace(":", "");
                string label = d.Name.TrimEnd('\\');
                if (!string.IsNullOrWhiteSpace(d.VolumeLabel))
                    label = $"{d.Name.TrimEnd('\\')} [{d.VolumeLabel}]";

                widget.Series.Add(new HudSeriesConfig
                {
                    SensorId = $"usb_transfer_{dName.ToLowerInvariant()}",
                    Label = label,
                    ColorHex = Palette[idx % Palette.Length],
                    MaxValue = 100f
                });
                idx++;
            }

            AddOrActivateWidget(widget);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void ApplyUsbPresetTransferSpeed()
        {
            var usbDrives = GetUsbDrives();
            if (usbDrives.Count == 0) return;

            var d = usbDrives[0];
            string dName = d.Name.TrimEnd('\\').Replace(":", "");
            string label = d.Name.TrimEnd('\\');
            if (!string.IsNullOrWhiteSpace(d.VolumeLabel))
                label = $"{d.Name.TrimEnd('\\')} [{d.VolumeLabel}]";

            var widget = new HudWidgetConfig
            {
                Title = $"Transferência USB ({label})",
                Category = "USB",
                X = 40,
                Y = 60,
                Width = 240,
                Height = 90,
                Series = new List<HudSeriesConfig>
                {
                    new() { SensorId = $"usb_read_{dName.ToLowerInvariant()}", Label = "Leitura MB/s", ColorHex = "#00E676", MaxValue = 100f },
                    new() { SensorId = $"usb_write_{dName.ToLowerInvariant()}", Label = "Gravação MB/s", ColorHex = "#FF3D00", MaxValue = 100f }
                }
            };

            AddOrActivateWidget(widget);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void ApplyUsbPresetIndividualDrive(string driveName)
        {
            string clean = driveName.TrimEnd('\\').Replace(":", "");
            string label = driveName.TrimEnd('\\');
            try
            {
                var dInfo = new DriveInfo(driveName);
                if (!string.IsNullOrWhiteSpace(dInfo.VolumeLabel))
                    label = $"{driveName.TrimEnd('\\')} [{dInfo.VolumeLabel}]";
            }
            catch { }

            var widget = new HudWidgetConfig
            {
                Title = $"USB {label}",
                Category = "USB",
                X = 40,
                Y = 60,
                Width = 230,
                Height = 90,
                Series = new List<HudSeriesConfig>
                {
                    new() { SensorId = $"usb_{clean.ToLowerInvariant()}", Label = "Atividade %", ColorHex = "#00E5FF", MaxValue = 100f },
                    new() { SensorId = $"usb_read_{clean.ToLowerInvariant()}", Label = "Leitura MB/s", ColorHex = "#00E676", MaxValue = 100f },
                    new() { SensorId = $"usb_write_{clean.ToLowerInvariant()}", Label = "Gravação MB/s", ColorHex = "#FF9100", MaxValue = 100f }
                }
            };

            AddOrActivateWidget(widget);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static List<DriveInfo> GetUsbDrives()
        {
            try
            {
                var drives = DriveInfo.GetDrives().Where(d => d.IsReady && d.DriveType == DriveType.Removable).ToList();
                if (drives.Count == 0)
                {
                    drives = DriveInfo.GetDrives().Where(d => d.IsReady && d.DriveType == DriveType.Fixed && !d.Name.StartsWith("C", StringComparison.OrdinalIgnoreCase)).ToList();
                }
                return drives;
            }
            catch
            {
                return new List<DriveInfo>();
            }
        }

        #endregion

        #region PRESETS INTELIGENTES DE REDE

        public static void ApplyNetworkPresetAllInOne()
        {
            var widget = new HudWidgetConfig
            {
                Title = "Rede Geral (Ethernet + Wi-Fi)",
                Category = "REDE",
                X = 40,
                Y = 60,
                Width = 240,
                Height = 95,
                Series = new List<HudSeriesConfig>
                {
                    new() { SensorId = "net_ethernet_down", Label = "Eth Down", ColorHex = "#00E676", MaxValue = 10000f },
                    new() { SensorId = "net_ethernet_up", Label = "Eth Up", ColorHex = "#00E5FF", MaxValue = 10000f },
                    new() { SensorId = "net_wifi_down", Label = "Wi-Fi Down", ColorHex = "#FFD600", MaxValue = 5000f },
                    new() { SensorId = "net_wifi_up", Label = "Wi-Fi Up", ColorHex = "#FF3D00", MaxValue = 5000f }
                }
            };
            AddOrActivateWidget(widget);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void ApplyNetworkPresetEthernet()
        {
            var widget = new HudWidgetConfig
            {
                Title = "Rede Ethernet (Down + Up)",
                Category = "REDE",
                X = 40,
                Y = 60,
                Width = 230,
                Height = 90,
                Series = new List<HudSeriesConfig>
                {
                    new() { SensorId = "net_ethernet_down", Label = "Down", ColorHex = "#00E676", MaxValue = 10000f },
                    new() { SensorId = "net_ethernet_up", Label = "Up", ColorHex = "#00E5FF", MaxValue = 10000f }
                }
            };
            AddOrActivateWidget(widget);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void ApplyNetworkPresetWifi()
        {
            var widget = new HudWidgetConfig
            {
                Title = "Rede Wi-Fi (Down + Up)",
                Category = "REDE",
                X = 40,
                Y = 60,
                Width = 230,
                Height = 90,
                Series = new List<HudSeriesConfig>
                {
                    new() { SensorId = "net_wifi_down", Label = "Down", ColorHex = "#FFD600", MaxValue = 5000f },
                    new() { SensorId = "net_wifi_up", Label = "Up", ColorHex = "#FF3D00", MaxValue = 5000f }
                }
            };
            AddOrActivateWidget(widget);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void ApplyNetworkPresetDownloadTotal()
        {
            var widget = new HudWidgetConfig
            {
                Title = "Download Total (Ethernet + Wi-Fi)",
                Category = "REDE",
                X = 40,
                Y = 60,
                Width = 230,
                Height = 90,
                Series = new List<HudSeriesConfig>
                {
                    new() { SensorId = "net_ethernet_down", Label = "Ethernet", ColorHex = "#00E676", MaxValue = 10000f },
                    new() { SensorId = "net_wifi_down", Label = "Wi-Fi", ColorHex = "#00E5FF", MaxValue = 5000f }
                }
            };
            AddOrActivateWidget(widget);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void ApplyNetworkPresetUploadTotal()
        {
            var widget = new HudWidgetConfig
            {
                Title = "Upload Total (Ethernet + Wi-Fi)",
                Category = "REDE",
                X = 40,
                Y = 60,
                Width = 230,
                Height = 90,
                Series = new List<HudSeriesConfig>
                {
                    new() { SensorId = "net_ethernet_up", Label = "Ethernet", ColorHex = "#FFD600", MaxValue = 10000f },
                    new() { SensorId = "net_wifi_up", Label = "Wi-Fi", ColorHex = "#FF3D00", MaxValue = 5000f }
                }
            };
            AddOrActivateWidget(widget);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void ApplyNetworkPresetMerged(string category) // Retrocompatibilidade
        {
            if (category.Equals("Wi-Fi", StringComparison.OrdinalIgnoreCase))
                ApplyNetworkPresetWifi();
            else
                ApplyNetworkPresetEthernet();
        }

        #endregion

        #region PRESETS TABELA DE TEXTO / CONKY LINUX (MOTHERBOARD & SISTEMA)

        public static void ApplyMotherboardPresetConky()
        {
            var sensors = new List<string>
            {
                "mobo_manufacturer",
                "mobo_model",
                "mobo_chipset",
                "mobo_bios_version",
                "mobo_bios_date",
                "mobo_gpu_bus",
                "mobo_pcie_link"
            };
            CreateCustomWidget("Placa-Mãe Conky", "MOTHERBOARD", sensors, HudGraphStyle.TextTableConky);
        }

        public static void ApplyBiosPresetConky()
        {
            var sensors = new List<string>
            {
                "mobo_bios_brand",
                "mobo_bios_version",
                "mobo_bios_date",
                "mobo_gpu_bus",
                "mobo_pcie_link",
                "mobo_bus_specs"
            };
            CreateCustomWidget("BIOS & Barramentos", "MOTHERBOARD", sensors, HudGraphStyle.TextTableConky);
        }

        public static void ApplySystemOverviewConky()
        {
            var sensors = new List<string>
            {
                "cpu_spec_name",
                "cpu_cores_threads",
                "cpu_total",
                "ram_usage_percent",
                "ram_type_channel",
                "os_caption",
                "os_uptime"
            };
            CreateCustomWidget("Visão Geral do Sistema", "MOTHERBOARD", sensors, HudGraphStyle.TextTableConky);
        }

        public static void ApplyDisksPresetConky()
        {
            var drives = DriveInfo.GetDrives().Where(d => d.IsReady).ToList();
            var sensors = new List<string>();
            foreach (var d in drives)
            {
                string dName = d.Name.TrimEnd('\\').Replace(":", "").ToLowerInvariant();
                sensors.Add($"disk_space_{dName}");
            }
            if (sensors.Count == 0) sensors.Add("disk_space_c");
            CreateCustomWidget("Armazenamento Conky", "DISCOS", sensors, HudGraphStyle.TextTableConky);
        }

        public static void ApplyCpuPresetConky()
        {
            int cores = HardwareMonitorService.Instance.ProcessorCount;
            var sensors = new List<string> { "cpu_total", "cpu_service" };
            int limit = Math.Min(cores, 8);
            for (int i = 0; i < limit; i++)
                sensors.Add($"cpu_core_{i}");

            CreateCustomWidget("Processador Conky", "CPU", sensors, HudGraphStyle.TextTableConky);
        }

        public static void ApplyRamPresetConky()
        {
            var sensors = new List<string>
            {
                "ram_usage_percent",
                "ram_used_gb",
                "ram_type_channel",
                "ram_speed",
                "ram_slots"
            };
            CreateCustomWidget("Memória RAM Conky", "RAM", sensors, HudGraphStyle.TextTableConky);
        }

        public static void ApplyUsbPresetConky()
        {
            var usbs = GetUsbDrives();
            var sensors = new List<string>();
            foreach (var u in usbs)
            {
                string uName = u.Name.TrimEnd('\\').Replace(":", "").ToLowerInvariant();
                sensors.Add($"usb_space_{uName}");
                sensors.Add($"usb_transfer_{uName}");
            }
            if (sensors.Count == 0) sensors.Add("ram_usage_percent");
            CreateCustomWidget("Dispositivos USB Conky", "USB", sensors, HudGraphStyle.TextTableConky);
        }

        public static HudWidgetConfig CreateMediaPlayerWidget()
        {
            var settings = JsonConfigService.Settings;
            var widget = NewMediaPlayerWidget();
            for (int suffix = 2; settings.HudWidgets.Any(existing => existing.Title == widget.Title); suffix++)
                widget.Title = $"Media Player ({suffix})";
            settings.HudWidgets.Add(widget);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
            return widget;
        }

        public static HudWidgetConfig CreateAudioWaveWidget()
        {
            var area = Screen.PrimaryScreen?.WorkingArea ?? Screen.GetWorkingArea(Point.Empty);
            const int width = 420, height = 78;
            var widget = new HudWidgetConfig
            {
                Title = "Barra Wave", Category = "EXTRAS", GraphStyle = HudGraphStyle.AudioWave,
                X = area.Left + (area.Width - width) / 2, Y = area.Bottom - height - 100,
                Width = width, Height = height, TitleColorHex = "#FFFFFF",
                AreaOpacity = 0, ShowTitle = false, ShowBorder = false, IsTopMost = false
            };
            var widgets = JsonConfigService.Settings.HudWidgets;
            for (int suffix = 2; widgets.Any(existing => existing.Title == widget.Title); suffix++)
                widget.Title = $"Barra Wave ({suffix})";
            widgets.Add(widget);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
            return widget;
        }

        public static HudWidgetConfig CreateTerminalNote()
        {
            var area = Screen.PrimaryScreen?.WorkingArea ?? Screen.GetWorkingArea(Point.Empty);
            const int width = 310, height = 190;
            const string title = "Nota de terminal";
            var widget = new HudWidgetConfig
            {
                Title = title, Category = "EXTRAS", GraphStyle = HudGraphStyle.NotesCheatSheet, NotesDisplayMode = 2,
                Width = width, Height = height, X = area.Left + (area.Width - width) / 2,
                Y = area.Top + (area.Height - height) / 2, ShowTitle = true, ShowBorder = true, IsTopMost = false,
                BackgroundColorHex = "#101714", AreaOpacity = 245, BorderColorHex = "#37664D",
                TextFontFamily = "Consolas", TextFontSize = 11, TitleColorHex = "#A5DDC0",
                NotesLeftColorHex = "#6DE5A1", NotesRightColorHex = "#E0F1E7", NotesRawText = ""
            };
            var widgets = JsonConfigService.Settings.HudWidgets;
            int offset = 0;
            for (int suffix = 2; widgets.Any(existing => existing.Title == widget.Title); suffix++)
            {
                widget.Title = $"{title} ({suffix})";
                offset = (offset + 24) % 144;
            }
            widget.X = Math.Clamp(widget.X + offset, area.Left, Math.Max(area.Left, area.Right - width));
            widget.Y = Math.Clamp(widget.Y + offset, area.Top, Math.Max(area.Top, area.Bottom - height));
            widgets.Add(widget);
            JsonConfigService.SaveSettings();
            ProfileManagerService.SaveCurrentToActiveProfile();
            SyncOpenWidgets();
            return widget;
        }

        private static HudWidgetConfig NewMediaPlayerWidget(int? left = null, int? top = null)
        {
            var area = Screen.PrimaryScreen?.WorkingArea ?? Screen.GetWorkingArea(Point.Empty);
            const int width = 330, height = 100;
            return new HudWidgetConfig
            {
                Title = "Media Player", Category = "EXTRAS", GraphStyle = HudGraphStyle.MediaPlayer,
                X = left ?? area.Right - width - 28, Y = top ?? area.Bottom - height - 28,
                Width = width, Height = height, TitleColorHex = "#FFFFFF",
                AreaOpacity = 0, ShowTitle = false, ShowBorder = false, IsTopMost = false
            };
        }

        private static void MigrateMediaWidget()
        {
            var settings = JsonConfigService.Settings;
            if (settings.MediaWidget is not { } previous) return;
            settings.MediaWidget = null;
            if (previous.ShowOnDesktop && !settings.HudWidgets.Any(widget => widget.GraphStyle == HudGraphStyle.MediaPlayer))
                settings.HudWidgets.Add(NewMediaPlayerWidget(previous.Left, previous.Top));
            JsonConfigService.SaveSettings();
        }

        public static void ApplyExtrasPresetDecorativePanel()
        {
            var area = Screen.PrimaryScreen?.WorkingArea ?? Screen.GetWorkingArea(Point.Empty);
            var panel = new HudWidgetConfig
            {
                Title = "Painel decorativo",
                Category = "EXTRAS",
                X = area.Left + (area.Width - 300) / 2,
                Y = area.Top + (area.Height - 160) / 2,
                Width = 300,
                Height = 160,
                GraphStyle = HudGraphStyle.DecorativePanel,
                ShowTitle = false,
                ShowBorder = true,
                BorderCornerRadius = 12,
                EnableGlassEffect = true,
                GlassEffectType = 2,
                AreaOpacity = 175,
                IsTopMost = false
            };
            AddOrActivateWidget(panel);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void ApplyExtrasPresetAnalogClock()
        {
            var area = Screen.PrimaryScreen?.WorkingArea ?? Screen.GetWorkingArea(Point.Empty);
            var clock = new HudWidgetConfig
            {
                Title = "Relógio analógico",
                Category = "EXTRAS",
                X = area.Left + (area.Width - 190) / 2,
                Y = area.Top + (area.Height - 190) / 2,
                Width = 190,
                Height = 190,
                GraphStyle = HudGraphStyle.DateTimeAnalog,
                DateTimeShowSeconds = true,
                ShowTitle = false,
                AreaOpacity = 0,
                IsTopMost = false
            };
            AddOrActivateWidget(clock);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void ApplyExtrasPresetTimeOnly()
        {
            var w = new HudWidgetConfig
            {
                Title = "Hora",
                Category = "EXTRAS",
                GraphStyle = HudGraphStyle.DateTimeDigital,
                DateTimeShowTime = true,
                DateTimeShowDayOfWeek = false,
                DateTimeShowDate = false,
                Width = 190,
                Height = 65,
                ShowBorder = true,
                AreaOpacity = 50,
                Series = new List<HudSeriesConfig>
                {
                    new() { SensorId = "extras_time", Label = "Hora", ColorHex = "#00FFCC" }
                }
            };
            AddOrActivateWidget(w);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void ApplyExtrasPresetDateOnly()
        {
            var w = new HudWidgetConfig
            {
                Title = "Data Completa",
                Category = "EXTRAS",
                GraphStyle = HudGraphStyle.DateTimeDigital,
                DateTimeShowTime = false,
                DateTimeShowDayOfWeek = true,
                DateTimeShowDate = true,
                Width = 220,
                Height = 65,
                ShowBorder = true,
                AreaOpacity = 50,
                Series = new List<HudSeriesConfig>
                {
                    new() { SensorId = "extras_date", Label = "Data", ColorHex = "#00FFCC" }
                }
            };
            AddOrActivateWidget(w);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void ApplyExtrasPresetDateTime()
        {
            var w = new HudWidgetConfig
            {
                Title = "Data & Hora",
                Category = "EXTRAS",
                GraphStyle = HudGraphStyle.DateTimeDigital,
                Width = 220,
                Height = 85,
                ShowBorder = true,
                AreaOpacity = 50,
                Series = new List<HudSeriesConfig>
                {
                    new() { SensorId = "extras_time", Label = "Hora", ColorHex = "#00FFCC" }
                }
            };
            AddOrActivateWidget(w);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void ApplyExtrasPresetCalendar()
        {
            var w = new HudWidgetConfig
            {
                Title = "Calendário",
                Category = "EXTRAS",
                GraphStyle = HudGraphStyle.CalendarMonth,
                Width = 240,
                Height = 210,
                ShowBorder = true,
                AreaOpacity = 50,
                CalendarHighlightTodayColorHex = "#00E676",
                CalendarWeekendColorHex = "#FF5252",
                Series = new List<HudSeriesConfig>
                {
                    new() { SensorId = "extras_calendar", Label = "Mês", ColorHex = "#00E676" }
                }
            };
            AddOrActivateWidget(w);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void ApplyExtrasPresetWeather(int daysCount)
        {
            var w = new HudWidgetConfig
            {
                Title = "Previsão do Tempo",
                Category = "EXTRAS",
                GraphStyle = HudGraphStyle.WeatherForecast,
                WeatherDaysCount = daysCount,
                Width = daysCount >= 7 ? 380 : 250,
                Height = 105,
                ShowBorder = true,
                AreaOpacity = 50,
                WeatherShowPrecipitation = true,
                WeatherShowMinMax = true,
                Series = new List<HudSeriesConfig>
                {
                    new() { SensorId = "extras_weather", Label = "Clima", ColorHex = "#FFD54F" }
                }
            };
            AddOrActivateWidget(w);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void ApplyExtrasPresetHotkeys()
        {
            var w = new HudWidgetConfig
            {
                Title = "Teclas de Atalho",
                Category = "EXTRAS",
                GraphStyle = HudGraphStyle.NotesCheatSheet,
                NotesDisplayMode = 0,
                NotesRawText = "Win + D = Mostrar Área de Trabalho\nCtrl + Shift + Esc = Gerenciador de Tarefas\nWin + E = Explorador de Arquivos\nAlt + Tab = Alternar Janelas Abertas\nWin + V = Histórico de Área de Transferência",
                Width = 260,
                Height = 150,
                ShowBorder = true,
                AreaOpacity = 50,
                Series = new List<HudSeriesConfig>
                {
                    new() { SensorId = "extras_notes", Label = "Atalhos", ColorHex = "#00E5FF" }
                }
            };
            AddOrActivateWidget(w);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void ApplyExtrasPresetNotes()
        {
            var w = new HudWidgetConfig
            {
                Title = "Bloco de Anotações",
                Category = "EXTRAS",
                GraphStyle = HudGraphStyle.NotesCheatSheet,
                NotesDisplayMode = 1,
                NotesRawText = "• Monitorar temperaturas em render\n• Backup semanal dos projetos\n• Verificar atualizações de driver",
                Width = 250,
                Height = 130,
                ShowBorder = true,
                AreaOpacity = 50,
                Series = new List<HudSeriesConfig>
                {
                    new() { SensorId = "extras_notes", Label = "Anotações", ColorHex = "#FFEB3B" }
                }
            };
            AddOrActivateWidget(w);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void ApplyExtrasPresetAsciiLogo()
        {
            var w = new HudWidgetConfig
            {
                Title = "PR Performance Control",
                Category = "EXTRAS",
                GraphStyle = HudGraphStyle.AsciiLogoNeofetch,
                Width = 380,
                Height = 290,
                ShowBorder = true,
                AreaOpacity = 50,
                Series = new List<HudSeriesConfig>
                {
                    new() { SensorId = "extras_ascii_logo", Label = "PR Logo", ColorHex = "#F4F4F4" }
                }
            };
            AddOrActivateWidget(w);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void ApplyNetworkPresetDetailsConky()
        {
            var w = new HudWidgetConfig
            {
                Title = "Informações de Rede",
                Category = "REDE",
                GraphStyle = HudGraphStyle.TextTableConky,
                Width = 280,
                Height = 190,
                ShowBorder = true,
                AreaOpacity = 50,
                Series = new List<HudSeriesConfig>
                {
                    new() { SensorId = "net_status", Label = "Status", ColorHex = "#00E676" },
                    new() { SensorId = "net_ip_local", Label = "IP Local (IPv4)", ColorHex = "#00E5FF" },
                    new() { SensorId = "net_localhost", Label = "Localhost", ColorHex = "#B388FF" },
                    new() { SensorId = "net_conn_type", Label = "Conexão", ColorHex = "#FFD54F" },
                    new() { SensorId = "net_vpn", Label = "VPN", ColorHex = "#FF5252" },
                    new() { SensorId = "net_proxy", Label = "Proxy", ColorHex = "#80CBC4" },
                    new() { SensorId = "net_gateway", Label = "Gateway", ColorHex = "#CFD8DC" },
                    new() { SensorId = "net_dns", Label = "DNS", ColorHex = "#90CAF9" }
                }
            };
            AddOrActivateWidget(w);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void ApplyCpuThermalPresetConky()
        {
            var w = new HudWidgetConfig
            {
                Title = "CPU & Temperatura",
                Category = "CPU",
                GraphStyle = HudGraphStyle.TextTableConky,
                Width = 260,
                Height = 145,
                ShowBorder = true,
                AreaOpacity = 50,
                Series = new List<HudSeriesConfig>
                {
                    new() { SensorId = "cpu_spec_name", Label = "Modelo", ColorHex = "#FFFFFF" },
                    new() { SensorId = "cpu_total", Label = "Uso Total", ColorHex = "#00E5FF" },
                    new() { SensorId = "cpu_temperature", Label = "Temperatura", ColorHex = "#FF5252" },
                    new() { SensorId = "cpu_clock", Label = "Frequência", ColorHex = "#FFD54F" },
                    new() { SensorId = "cpu_power", Label = "Consumo", ColorHex = "#FF9100" }
                }
            };
            AddOrActivateWidget(w);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static void ApplyGpuPresetConky()
        {
            var w = new HudWidgetConfig
            {
                Title = "GPU Status",
                Category = "GPU",
                GraphStyle = HudGraphStyle.TextTableConky,
                Width = 260,
                Height = 145,
                ShowBorder = true,
                AreaOpacity = 50,
                Series = new List<HudSeriesConfig>
                {
                    new() { SensorId = "gpu_name", Label = "Placa de Vídeo", ColorHex = "#FFFFFF" },
                    new() { SensorId = "gpu_usage", Label = "Uso 3D", ColorHex = "#FF3D00" },
                    new() { SensorId = "gpu_temperature", Label = "Temperatura", ColorHex = "#FF5252" },
                    new() { SensorId = "gpu_fan", Label = "Ventoinha GPU", ColorHex = "#00E5FF" },
                    new() { SensorId = "gpu_vram", Label = "VRAM", ColorHex = "#FFD54F" }
                }
            };
            AddOrActivateWidget(w);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        #endregion

        public static void RemoveWidgetsByCategory(string category)
        {
            JsonConfigService.Settings.HudWidgets.RemoveAll(w => string.Equals(w.Category, category, StringComparison.OrdinalIgnoreCase));
        }

        public static void ToggleWidget(string widgetId, bool enabled)
        {
            var w = JsonConfigService.Settings.HudWidgets.FirstOrDefault(x => x.Id == widgetId);
            if (w != null)
            {
                w.IsEnabled = enabled;
                JsonConfigService.SaveSettings();
                SyncOpenWidgets();
            }
        }

        public static void DeleteWidget(string widgetId)
        {
            JsonConfigService.Settings.HudWidgets.RemoveAll(x => x.Id == widgetId);
            JsonConfigService.SaveSettings();
            SyncOpenWidgets();
        }

        public static DesktopHudWidgetForm? GetOpenWidget(string id)
        {
            return _openForms.FirstOrDefault(f => f.Config.Id == id);
        }

        public static void UpdateWidgetTopMost(string id, bool isTopMost)
        {
            var form = GetOpenWidget(id);
            if (form != null)
            {
                form.SetTopMost(isTopMost);
            }
        }

        public static void UpdateWidgetReversed(string id, bool isReversed)
        {
            var form = GetOpenWidget(id);
            if (form != null)
            {
                form.SetReversed(isReversed);
            }
        }

        public static void UpdateWidgetFrozen(string id, bool isFrozen)
        {
            var form = GetOpenWidget(id);
            if (form != null)
            {
                form.SetFrozen(isFrozen);
            }
        }

        public static void RefreshWidget(string id)
        {
            var form = GetOpenWidget(id);
            if (form != null)
            {
                form.ApplyConfig();
            }
        }

        public static void ToggleAll(bool visible)
        {
            foreach (var form in _openForms)
            {
                if (visible) form.Show();
                else form.Hide();
            }
            if (visible) ApplyWidgetLayers();
        }

        // ==========================================
        // SISTEMA DE MULTI-SELEÇÃO E ALINHAMENTO
        // ==========================================
        private static readonly HashSet<string> _selectedWidgetIds = new();

        public static bool IsWidgetSelected(string id) => _selectedWidgetIds.Contains(id);
        public static int SelectedWidgetsCount => _selectedWidgetIds.Count;

        public static List<DesktopHudWidgetForm> GetSelectedForms()
        {
            return _openForms.Where(f => _selectedWidgetIds.Contains(f.Config.Id)).ToList();
        }

        public static void ToggleWidgetSelection(DesktopHudWidgetForm form)
        {
            string id = form.Config.Id;
            if (_selectedWidgetIds.Contains(id))
            {
                _selectedWidgetIds.Remove(id);
            }
            else
            {
                _selectedWidgetIds.Add(id);
            }

            form.Invalidate();

            WidgetSelectionChanged?.Invoke();
            var toolbar = DesktopHudAlignmentToolbar.Instance;
            if (_selectedWidgetIds.Count >= 2)
            {
                toolbar.UpdateCount(_selectedWidgetIds.Count, form.Location);
                if (!toolbar.Visible)
                {
                    toolbar.Show();
                }
                toolbar.BringToFront();
            }
            else
            {
                toolbar.Hide();
            }
        }

        public static void ClearSelection()
        {
            var selected = GetSelectedForms();
            _selectedWidgetIds.Clear();
            foreach (var f in selected)
            {
                f.Invalidate();
            }
            DesktopHudAlignmentToolbar.Instance.Hide();
            WidgetSelectionChanged?.Invoke();
        }

        public static void AlignSelectedLeft()
        {
            var forms = GetSelectedForms();
            if (forms.Count < 2) return;

            int minX = forms.Min(f => f.Left);
            foreach (var f in forms)
            {
                f.Left = minX;
                f.Config.X = minX;
                f.Invalidate();
            }
            JsonConfigService.SaveSettings();
        }

        public static void AlignSelectedCenterH()
        {
            var forms = GetSelectedForms();
            if (forms.Count < 2) return;

            int avgCenter = (int)forms.Average(f => f.Left + f.Width / 2);
            foreach (var f in forms)
            {
                int newX = avgCenter - (f.Width / 2);
                f.Left = newX;
                f.Config.X = newX;
                f.Invalidate();
            }
            JsonConfigService.SaveSettings();
        }

        public static void AlignSelectedRight()
        {
            var forms = GetSelectedForms();
            if (forms.Count < 2) return;

            int maxRight = forms.Max(f => f.Right);
            foreach (var f in forms)
            {
                int newX = maxRight - f.Width;
                f.Left = newX;
                f.Config.X = newX;
                f.Invalidate();
            }
            JsonConfigService.SaveSettings();
        }

        public static void AlignSelectedTop()
        {
            var forms = GetSelectedForms();
            if (forms.Count < 2) return;

            int minY = forms.Min(f => f.Top);
            foreach (var f in forms)
            {
                f.Top = minY;
                f.Config.Y = minY;
                f.Invalidate();
            }
            JsonConfigService.SaveSettings();
        }

        public static void AlignSelectedCenterV()
        {
            var forms = GetSelectedForms();
            if (forms.Count < 2) return;

            int avgCenter = (int)forms.Average(f => f.Top + f.Height / 2);
            foreach (var f in forms)
            {
                int newY = avgCenter - (f.Height / 2);
                f.Top = newY;
                f.Config.Y = newY;
                f.Invalidate();
            }
            JsonConfigService.SaveSettings();
        }

        public static void AlignSelectedBottom()
        {
            var forms = GetSelectedForms();
            if (forms.Count < 2) return;

            int maxBottom = forms.Max(f => f.Bottom);
            foreach (var f in forms)
            {
                int newY = maxBottom - f.Height;
                f.Top = newY;
                f.Config.Y = newY;
                f.Invalidate();
            }
            JsonConfigService.SaveSettings();
        }

        public static void MakeSameWidth()
        {
            var forms = GetSelectedForms();
            if (forms.Count < 2) return;

            int maxW = forms.Max(f => f.Width);
            foreach (var f in forms)
            {
                f.Width = maxW;
                f.Config.Width = maxW;
                f.Invalidate();
            }
            JsonConfigService.SaveSettings();
        }

        public static void MakeSameHeight()
        {
            var forms = GetSelectedForms();
            if (forms.Count < 2) return;

            int maxH = forms.Max(f => f.Height);
            foreach (var f in forms)
            {
                f.Height = maxH;
                f.Config.Height = maxH;
                f.Invalidate();
            }
            JsonConfigService.SaveSettings();
        }

        public static void DistributeVertical(int customGap = -1)
        {
            var forms = GetSelectedForms().OrderBy(f => f.Top).ToList();
            if (forms.Count < 2) return;

            if (customGap >= 0)
            {
                int curY = forms[0].Top;
                for (int i = 0; i < forms.Count; i++)
                {
                    forms[i].Top = curY;
                    forms[i].Config.Y = curY;
                    forms[i].Invalidate();
                    curY += forms[i].Height + customGap;
                }
            }
            else
            {
                int totalHeights = forms.Sum(f => f.Height);
                int totalSpan = forms.Last().Bottom - forms.First().Top;
                int freeSpace = totalSpan - totalHeights;
                int gap = Math.Max(0, freeSpace / (forms.Count - 1));

                int curY = forms[0].Top;
                for (int i = 0; i < forms.Count; i++)
                {
                    forms[i].Top = curY;
                    forms[i].Config.Y = curY;
                    forms[i].Invalidate();
                    curY += forms[i].Height + gap;
                }
            }
            JsonConfigService.SaveSettings();
        }

        public static void DistributeHorizontal(int customGap = -1)
        {
            var forms = GetSelectedForms().OrderBy(f => f.Left).ToList();
            if (forms.Count < 2) return;

            if (customGap >= 0)
            {
                int curX = forms[0].Left;
                for (int i = 0; i < forms.Count; i++)
                {
                    forms[i].Left = curX;
                    forms[i].Config.X = curX;
                    forms[i].Invalidate();
                    curX += forms[i].Width + customGap;
                }
            }
            else
            {
                int totalWidths = forms.Sum(f => f.Width);
                int totalSpan = forms.Last().Right - forms.First().Left;
                int freeSpace = totalSpan - totalWidths;
                int gap = Math.Max(0, freeSpace / (forms.Count - 1));

                int curX = forms[0].Left;
                for (int i = 0; i < forms.Count; i++)
                {
                    forms[i].Left = curX;
                    forms[i].Config.X = curX;
                    forms[i].Invalidate();
                    curX += forms[i].Width + gap;
                }
            }
            JsonConfigService.SaveSettings();
        }

        public static void SnapColumnStack(int gap = 4)
        {
            var forms = GetSelectedForms().OrderBy(f => f.Top).ToList();
            if (forms.Count < 2) return;

            int minX = forms.Min(f => f.Left);
            int maxW = forms.Max(f => f.Width);

            int curY = forms[0].Top;
            for (int i = 0; i < forms.Count; i++)
            {
                forms[i].Left = minX;
                forms[i].Config.X = minX;
                forms[i].Width = maxW;
                forms[i].Config.Width = maxW;
                forms[i].Top = curY;
                forms[i].Config.Y = curY;
                forms[i].Invalidate();
                curY += forms[i].Height + gap;
            }
            JsonConfigService.SaveSettings();
        }
    }
}
