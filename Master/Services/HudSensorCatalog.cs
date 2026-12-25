using System.IO;

namespace Master.Services;

internal static class HudSensorCatalog
{
    internal readonly record struct Choice(string Id, string Label)
    {
        public override string ToString() => Label;
    }

    internal static List<Choice> ForCategory(string category)
    {
        var choices = new List<Choice>();
        void Add(string label, string id) => choices.Add(new Choice(id, label));

        switch (category.ToUpperInvariant())
        {
            case "CPU":
                int cores = HardwareMonitorService.Instance.ProcessorCount;
                Add("⭐ CPU Total", "cpu_total");
                Add("⚙️ CPU Serviço", "cpu_service");
                Add("Ventoinha CPU (RPM)", "cpu_fan");
                Add("🌡️ Temp. CPU (°C)", "cpu_temperature");
                Add("⚡ Consumo CPU (W)", "cpu_power");
                Add("⚡ Tensão VCore (V)", "cpu_voltage");
                for (int i = 0; i < cores; i++)
                {
                    Add($"C#{i}", $"cpu_core_{i}");
                }
                Add("📝 Modelo CPU [Texto]", "cpu_spec_name");
                Add("📝 Socket [Texto]", "cpu_socket");
                Add("📝 Cores / Threads [Texto]", "cpu_cores_threads");
                Add("📝 Clock Base [Texto]", "cpu_clock");
                Add("📝 Litografia [Texto]", "cpu_technology");
                Add("📝 Codinome [Texto]", "cpu_codename");
                Add("📝 TDP Máximo [Texto]", "cpu_tdp");
                break;

            case "GPU":
                Add("🎮 GPU 3D Engine", "gpu_usage");
                Add("🌡️ Temp. GPU (°C)", "gpu_temperature");
                Add("⚡ Consumo GPU (W)", "gpu_power");
                Add("⚡ Clock GPU (MHz)", "gpu_clock");
                Add("🌪️ Ventoinha GPU (RPM)", "gpu_fan");
                Add("📝 Placa Gráfica [Texto]", "gpu_name");
                Add("📝 Versão do Driver [Texto]", "gpu_driver");
                Add("📝 VRAM Total [Texto]", "gpu_vram");
                Add("📝 Resolução Atual [Texto]", "gpu_resolution");
                break;

            case "RAM":
                Add("📊 Uso da Memória %", "ram_usage_percent");
                Add("💾 Memória Utilizada (GB)", "ram_used_gb");
                Add("🌡️ Temp. RAM (°C)", "ram_temperature");
                Add("💾 RAM Disponível", "ram_available");
                Add("📄 Memória Virtual / Paging", "ram_virtual");
                Add("📝 Tipo & Canal [Texto]", "ram_type_channel");
                Add("📝 Velocidade RAM [Texto]", "ram_speed");
                Add("📝 Módulos Instalados [Texto]", "ram_slots");
                Add("📝 Tamanho Total [Texto]", "ram_size");
                break;

            case "REDE":
            case "ETHERNET":
            case "WI-FI":
                Add("🌐 Ethernet Download", "net_ethernet_down");
                Add("🌐 Ethernet Upload", "net_ethernet_up");
                Add("📡 Wi-Fi Download", "net_wifi_down");
                Add("📡 Wi-Fi Upload", "net_wifi_up");
                Add("⚡ Status da Conexão", "net_status");
                Add("🌐 IP Local (IPv4)", "net_ip_local");
                Add("🌐 Endereço IPv6", "net_ip_v6");
                Add("🏠 Localhost (127.0.0.1)", "net_localhost");
                Add("🔌 Tipo de Conexão", "net_conn_type");
                Add("🛡️ Status VPN", "net_vpn");
                Add("🌐 Status Proxy", "net_proxy");
                Add("🚪 Gateway Padrão", "net_gateway");
                Add("📡 Servidores DNS", "net_dns");
                Add("🏷️ Interface Ativa", "net_adapter");
                Add("🔒 Endereço MAC", "net_mac");
                Add("🖥️ Nome na Rede (Host)", "net_hostname");
                break;

            case "DISCOS":
                Add("🌡️ Temp. Discos (°C)", "disk_temperature");
                Add("🛡️ Saúde SMART (%)", "disk_health");
                try
                {
                    var drives = DriveInfo.GetDrives().Where(d => d.IsReady).ToList();
                    foreach (var d in drives)
                    {
                        string dName = d.Name.TrimEnd('\\').Replace(":", "");
                        string dLabel = string.IsNullOrWhiteSpace(d.VolumeLabel) ? d.Name.TrimEnd('\\') : $"{d.Name.TrimEnd('\\')} [{d.VolumeLabel}]";
                        Add($"💾 {dLabel} Espaço Usado %", $"disk_space_{dName.ToLowerInvariant()}");
                        Add($"📥 {dLabel} Leitura", $"disk_read_{dName.ToLowerInvariant()}");
                        Add($"📤 {dLabel} Gravação", $"disk_write_{dName.ToLowerInvariant()}");
                        Add($"⏱️ {dLabel} Atividade %", $"disk_{dName.ToLowerInvariant()}");
                    }
                }
                catch { }
                break;

            case "USB":
                var usbs = DesktopHudManager.GetUsbDrives();
                if (usbs.Count > 0)
                {
                    foreach (var u in usbs)
                    {
                        string uName = u.Name.TrimEnd('\\').Replace(":", "");
                        string uLabel = string.IsNullOrWhiteSpace(u.VolumeLabel) ? u.Name.TrimEnd('\\') : $"{u.Name.TrimEnd('\\')} [{u.VolumeLabel}]";
                        Add($"💾 {uLabel} Espaço Usado %", $"usb_space_{uName.ToLowerInvariant()}");
                        Add($"⚡ {uLabel} Transferência", $"usb_transfer_{uName.ToLowerInvariant()}");
                        Add($"📥 {uLabel} Leitura", $"usb_read_{uName.ToLowerInvariant()}");
                        Add($"📤 {uLabel} Gravação", $"usb_write_{uName.ToLowerInvariant()}");
                    }
                }
                else
                {
                    Add("⚠️ Nenhum USB conectado no momento", "none");
                }
                break;

            case "MOTHERBOARD":

                Add("🌡️ Temp. Placa-Mãe (°C)", "mobo_temperature");
                Add("🌪️ Fan CPU Cooler (RPM)", "mobo_fan_cpu");
                Add("🌪️ Ventoinhas da placa-mãe (RPM)", "mobo_fan_sys");
                Add("⚡ Tensão VCore (V)", "mobo_vcore");
                Add("🏷️ Fabricante [Texto]", "mobo_manufacturer");
                Add("🏷️ Modelo Placa-Mãe [Texto]", "mobo_model");
                Add("🏷️ Chipset [Texto]", "mobo_chipset");
                Add("🏷️ Southbridge [Texto]", "mobo_southbridge");
                Add("🏷️ Versão BIOS [Texto]", "mobo_bios_version");
                Add("🏷️ Data da BIOS [Texto]", "mobo_bios_date");
                Add("🏷️ Marca da BIOS [Texto]", "mobo_bios_brand");
                Add("🏷️ Interface GPU [Texto]", "mobo_gpu_bus");
                Add("🏷️ Link PCIe Atual [Texto]", "mobo_pcie_link");
                Add("🏷️ Barramento Specs [Texto]", "mobo_bus_specs");
                Add("🖥️ Sistema Operacional [Texto]", "os_caption");
                Add("⏱️ Tempo de Atividade [Texto]", "os_uptime");
                break;

            case "EXTRAS":
                Add("⏰ Hora (HH:mm / HH:mm:ss)", "extras_time");
                Add("📅 Dia da Semana (Segunda-feira)", "extras_dayofweek");
                Add("📆 Data Completa (20 de novembro)", "extras_date");
                Add("🗓️ Calendário do Mês", "extras_calendar");
                Add("⛅ Previsão do Tempo (Multi-Dias)", "extras_weather");
                Add("📋 Atalhos & Comandos (Cheat Sheet)", "extras_notes");
                Add("🏷️ Logo PR Performance (ASCII Neofetch)", "extras_ascii_logo");
                break;

            default:
                var regSensors = HardwareMonitorService.Instance.RegisteredSensors
                    .Where(s => string.Equals(s.Category, category, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                foreach (var s in regSensors)
                {
                    Add(s.Name, s.Id);
                }
                break;
        }

        if (category.Equals("CPU", StringComparison.OrdinalIgnoreCase) ||
            category.Equals("Motherboard", StringComparison.OrdinalIgnoreCase))
        {
            foreach (var fan in Hardware.LiveHardwareSensors.GetBoardFanSensors())
                Add($"{fan.Name} · Placa-mãe (RPM)", fan.Id);
        }

        return choices;
    }
}
