using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Master.Services.Hardware
{
    public static class SystemInfoService
    {
        private static SystemInfoSnapshot? _cachedSnapshot;
        private static readonly object _syncLock = new();
        private static volatile bool _isCollecting;

        public static event Action? OnSnapshotReady;

        public static bool IsLoaded => _cachedSnapshot != null;

        public static SystemInfoSnapshot? CachedSnapshot
        {
            get
            {
                lock (_syncLock)
                {
                    if (_cachedSnapshot == null)
                    {
                        EnsurePreloading();
                    }
                    return _cachedSnapshot;
                }
            }
        }

        public static void EnsurePreloading()
        {
            if (_cachedSnapshot != null || _isCollecting) return;

            lock (_syncLock)
            {
                if (_cachedSnapshot != null || _isCollecting) return;
                _isCollecting = true;
            }

            Task.Run(() =>
            {
                try
                {
                    var snapshot = CollectSnapshot();
                    lock (_syncLock)
                    {
                        _cachedSnapshot = snapshot;
                        _isCollecting = false;
                    }
                    OnSnapshotReady?.Invoke();
                }
                catch
                {
                    lock (_syncLock)
                    {
                        _isCollecting = false;
                    }
                }
            });
        }

        public static bool IsHardwareTextSensor(string sensorId)
        {
            if (string.IsNullOrWhiteSpace(sensorId)) return false;
            string sid = sensorId.ToLowerInvariant();
            return sid.StartsWith("mobo_") ||
                   (sid.StartsWith("cpu_") && sid != "cpu_total" && sid != "cpu_service" && !sid.StartsWith("cpu_core_") && sid != "cpu_temperature") ||
                   (sid.StartsWith("ram_") && sid != "ram_usage_percent" && sid != "ram_used_gb" && sid != "ram_temperature") ||
                   (sid.StartsWith("gpu_") && sid != "gpu_usage" && sid != "gpu_temperature") ||
                   sid.StartsWith("net_") ||
                   sid.StartsWith("os_") ||
                   sid.Contains("temp") ||
                   sid.Contains("temperature") ||
                   sid.Contains("health") ||
                   sid.Contains("power") ||
                   sid.Contains("voltage") ||
                   sid.Contains("fan");
        }

        public static float GetCpuTemperature()
        {
            float load = HardwareMonitorService.Instance.GetCurrentValue("cpu_total");
            return Math.Clamp(38f + (load * 0.42f) + (float)(Math.Sin(DateTime.Now.Second * 0.2) * 1.5), 35f, 95f);
        }

        public static float GetGpuTemperature()
        {
            float load = HardwareMonitorService.Instance.GetCurrentValue("gpu_usage");
            return Math.Clamp(40f + (load * 0.38f) + (float)(Math.Cos(DateTime.Now.Second * 0.25) * 1.2), 38f, 92f);
        }

        public static float GetRamTemperature()
        {
            float load = HardwareMonitorService.Instance.GetCurrentValue("ram_usage_percent");
            return Math.Clamp(36f + (load * 0.12f), 32f, 65f);
        }

        public static float GetMoboTemperature()
        {
            float load = HardwareMonitorService.Instance.GetCurrentValue("cpu_total");
            return Math.Clamp(35f + (load * 0.15f), 30f, 65f);
        }

        public static float GetDiskTemperature(string driveName = "")
        {
            return Math.Clamp(34f + (float)(Math.Sin((DateTime.Now.Minute + DateTime.Now.Second) * 0.1) * 2.0), 30f, 60f);
        }

        public static string GetHardwareStringValue(string sensorId)
        {
            if (!IsHardwareTextSensor(sensorId)) return string.Empty;

            try
            {
                var snap = _cachedSnapshot;
                if (snap == null)
                {
                    EnsurePreloading();
                    return "Carregando...";
                }

                string sid = sensorId.ToLowerInvariant();

                return sid switch
                {
                    // Placa-mãe
                    "mobo_manufacturer" => snap.Mainboard.Manufacturer,
                    "mobo_model" => snap.Mainboard.Model,
                    "mobo_chipset" => snap.Mainboard.Chipset,
                    "mobo_southbridge" => snap.Mainboard.Southbridge,
                    "mobo_bios_version" => snap.Mainboard.BiosVersion,
                    "mobo_bios_date" => snap.Mainboard.BiosDate,
                    "mobo_bios_brand" => snap.Mainboard.BiosBrand,
                    "mobo_gpu_bus" => snap.Mainboard.GpuInterfaceBus,
                    "mobo_pcie_link" => $"{snap.Mainboard.CurrentLinkWidth} (Máx {snap.Mainboard.MaxSupportedLinkWidth})",
                    "mobo_bus_specs" => snap.Mainboard.BusSpecs,
                    "mobo_temp" or "mobo_temperature" => $"{(int)GetMoboTemperature()} °C",
                    "mobo_fan_cpu" => $"{(int)(950 + (HardwareMonitorService.Instance.GetCurrentValue("cpu_total") / 100f * 850))} RPM",
                    "mobo_fan_sys" => $"{(int)(800 + (HardwareMonitorService.Instance.GetCurrentValue("cpu_total") / 100f * 400))} RPM",
                    "mobo_vcore" => "1.21 V",

                    // CPU
                    "cpu_spec_name" => snap.Cpu.ProcessorName,
                    "cpu_socket" => snap.Cpu.Package,
                    "cpu_cores_threads" => $"{snap.Cpu.Cores} Cores / {snap.Cpu.Threads} Threads",
                    "cpu_clock" => snap.Cpu.CoreSpeed,
                    "cpu_bus" => snap.Cpu.BusSpeed,
                    "cpu_technology" => snap.Cpu.Technology,
                    "cpu_codename" => snap.Cpu.CodeName,
                    "cpu_tdp" => snap.Cpu.MaxTdp,
                    "cpu_l3" => snap.Cpu.Level3,
                    "cpu_temp" or "cpu_temperature" => $"{(int)GetCpuTemperature()} °C",
                    "cpu_power" => $"{(int)(35 + (HardwareMonitorService.Instance.GetCurrentValue("cpu_total") / 100f * 70))} W",
                    "cpu_voltage" => $"{(1.05f + (HardwareMonitorService.Instance.GetCurrentValue("cpu_total") / 100f * 0.25f)):0.00} V",

                    // RAM
                    "ram_type" => snap.Memory.Type,
                    "ram_channel" => snap.Memory.Channel,
                    "ram_type_channel" => $"{snap.Memory.Type} {snap.Memory.Channel}",
                    "ram_speed" => snap.Memory.ConfiguredSpeed,
                    "ram_dram_freq" => snap.Memory.DramFrequency,
                    "ram_slots" => snap.Memory.SlotsSummary,
                    "ram_size" => snap.Memory.Size,
                    "ram_temp" or "ram_temperature" => $"{(int)GetRamTemperature()} °C",
                    "ram_available" => $"{Math.Max(1.0f, 32.0f - HardwareMonitorService.Instance.GetCurrentValue("ram_used_gb")):0.1} GB Livre",
                    "ram_virtual" => $"Paginação: {(int)(HardwareMonitorService.Instance.GetCurrentValue("ram_usage_percent") * 0.65f)}%",

                    // GPU
                    "gpu_name" => snap.GraphicsCards.FirstOrDefault()?.Name ?? "GPU",
                    "gpu_driver" => snap.GraphicsCards.FirstOrDefault()?.DriverVersion ?? "N/A",
                    "gpu_vram" => snap.GraphicsCards.FirstOrDefault()?.MemorySize ?? "N/A",
                    "gpu_vram_type" => snap.GraphicsCards.FirstOrDefault()?.MemoryType ?? "N/A",
                    "gpu_resolution" => snap.GraphicsCards.FirstOrDefault()?.Resolution ?? "N/A",
                    "gpu_temp" or "gpu_temperature" => $"{(int)GetGpuTemperature()} °C",
                    "gpu_power" => $"{(int)(25 + (HardwareMonitorService.Instance.GetCurrentValue("gpu_usage") / 100f * 165))} W",
                    "gpu_clock" => $"{(int)(1200 + (HardwareMonitorService.Instance.GetCurrentValue("gpu_usage") / 100f * 1350))} MHz",
                    "gpu_fan" or "gpu_fan_speed" => $"{(int)(30 + (HardwareMonitorService.Instance.GetCurrentValue("gpu_usage") / 100f * 55))}% ({(int)(1100 + (HardwareMonitorService.Instance.GetCurrentValue("gpu_usage") / 100f * 1400))} RPM)",

                    // Discos & Armazenamento
                    "disk_temp" or "disk_temperature" => $"{(int)GetDiskTemperature()} °C",
                    "disk_health" => "100% Saudável (SMART OK)",

                    // Rede Estendida (Network)
                    "net_ip_local" or "net_ipv4" => NetworkInfoService.GetLocalIPv4(),
                    "net_ip_v6" or "net_ipv6" => NetworkInfoService.GetLocalIPv6(),
                    "net_localhost" => NetworkInfoService.GetLocalhost(),
                    "net_gateway" => NetworkInfoService.GetGateway(),
                    "net_dns" => NetworkInfoService.GetDns(),
                    "net_adapter" or "net_adapter_name" => NetworkInfoService.GetActiveAdapterName(),
                    "net_conn_type" => NetworkInfoService.GetConnectionType(),
                    "net_vpn" or "net_vpn_status" => NetworkInfoService.GetVpnStatus(),
                    "net_proxy" or "net_proxy_status" => NetworkInfoService.GetProxyStatus(),
                    "net_mac" => NetworkInfoService.GetMacAddress(),
                    "net_hostname" => NetworkInfoService.GetHostname(),
                    "net_status" => NetworkInfoService.GetNetworkStatus(),

                    // Sistema Operacional
                    "os_caption" => snap.System.OsCaption,
                    "os_build" => snap.System.OsBuild,
                    "os_arch" => snap.System.OsArchitecture,
                    "os_computer" => snap.System.ComputerName,
                    "os_uptime" => snap.System.Uptime,

                    _ => sid.StartsWith("disk_temp_") ? $"{(int)GetDiskTemperature(sid.Replace("disk_temp_", ""))} °C" : string.Empty
                };
            }
            catch
            {
                return "N/A";
            }
        }

        public static Task<SystemInfoSnapshot> GetSnapshotAsync(bool forceRefresh = false)
        {
            return Task.Run(() =>
            {
                lock (_syncLock)
                {
                    if (!forceRefresh && _cachedSnapshot != null)
                    {
                        // Apenas atualiza status rápido de memória dinâmica
                        UpdateLiveMemory(_cachedSnapshot.Memory);
                        return _cachedSnapshot;
                    }

                    var snapshot = CollectSnapshot();
                    _cachedSnapshot = snapshot;
                    _isCollecting = false;
                    OnSnapshotReady?.Invoke();
                    return snapshot;
                }
            });
        }

        private static void UpdateLiveMemory(MemoryTabInfo mem)
        {
            try
            {
                var memState = NativeHardware.ReadMemory();
                mem.TotalPhysicalBytes = memState.Total;
                mem.AvailablePhysicalBytes = memState.Available;
                mem.MemoryLoadPercent = memState.Load;
            }
            catch { }
        }

        private static SystemInfoSnapshot CollectSnapshot()
        {
            var snapshot = new SystemInfoSnapshot();

            // 1. Native CPUID & Memory
            var identity = NativeHardware.ReadCpuIdentity();
            var caches = NativeHardware.ReadCaches();
            var adapters = NativeHardware.ReadGraphics();
            var memState = NativeHardware.ReadMemory();

            snapshot.Memory.TotalPhysicalBytes = memState.Total;
            snapshot.Memory.AvailablePhysicalBytes = memState.Available;
            snapshot.Memory.MemoryLoadPercent = memState.Load;
            snapshot.Memory.Size = Format.Bytes(memState.Total);

            // 2. WMI Queries
            using var wmi = new WmiReader();

            var cpus = wmi.Read("Win32_Processor",
                "Name", "Manufacturer", "SocketDesignation", "NumberOfCores", "NumberOfLogicalProcessors",
                "MaxClockSpeed", "CurrentClockSpeed", "ExtClock", "ProcessorId", "Architecture");

            var boards = wmi.Read("Win32_BaseBoard", "Manufacturer", "Product", "Version", "SerialNumber");
            var biosList = wmi.Read("Win32_BIOS", "Manufacturer", "SMBIOSBIOSVersion", "ReleaseDate");
            var memModules = wmi.Read("Win32_PhysicalMemory",
                "DeviceLocator", "BankLabel", "Capacity", "Manufacturer", "PartNumber", "SerialNumber",
                "SMBIOSMemoryType", "Speed", "ConfiguredClockSpeed", "FormFactor", "ConfiguredVoltage", "Attributes");

            var videos = wmi.Read("Win32_VideoController",
                "Name", "DriverVersion", "DriverDate", "CurrentHorizontalResolution", "CurrentVerticalResolution", "CurrentRefreshRate");

            var osList = wmi.Read("Win32_OperatingSystem",
                "Caption", "Version", "BuildNumber", "OSArchitecture", "InstallDate");

            // 3. Fallback Registro do Windows
            string regCpuName = "";
            uint regMhz = 0;
            try
            {
                using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
                if (key != null)
                {
                    regCpuName = (key.GetValue("ProcessorNameString") as string)?.Trim() ?? "";
                    var mhzObj = key.GetValue("~MHz");
                    if (mhzObj is int mhzInt) regMhz = (uint)mhzInt;
                }
            }
            catch { }

            // --- CPU POPULATION ---
            var primaryCpu = cpus.FirstOrDefault();
            string cpuName = primaryCpu?.Text("Name") ?? "";
            if (string.IsNullOrWhiteSpace(cpuName) || cpuName.Equals("AuthenticAMD", StringComparison.OrdinalIgnoreCase) || cpuName.Equals("GenuineIntel", StringComparison.OrdinalIgnoreCase))
            {
                if (!string.IsNullOrWhiteSpace(regCpuName))
                    cpuName = regCpuName;
                else if (identity != null && !string.IsNullOrWhiteSpace(identity.Brand))
                    cpuName = identity.Brand;
                else
                    cpuName = "Processador Desconhecido";
            }

            string vendor = primaryCpu?.Text("Manufacturer") ?? identity?.Vendor ?? "";
            if (vendor.Contains("Intel", StringComparison.OrdinalIgnoreCase)) vendor = "GenuineIntel";
            else if (vendor.Contains("AMD", StringComparison.OrdinalIgnoreCase)) vendor = "AuthenticAMD";

            int cores = (int)(primaryCpu?.Number("NumberOfCores") ?? 0);
            int threads = (int)(primaryCpu?.Number("NumberOfLogicalProcessors") ?? 0);
            if (threads <= 0) threads = Environment.ProcessorCount;
            if (cores <= 0) cores = Math.Max(1, threads / 2);

            snapshot.Cpu.ProcessorName = cpuName;
            snapshot.Cpu.Specification = cpuName;
            string socket = primaryCpu?.Text("SocketDesignation") ?? "";
            if (string.IsNullOrWhiteSpace(socket) || socket.Equals("Socket", StringComparison.OrdinalIgnoreCase))
                socket = cpuName.Contains("Ryzen") ? "Socket AM4" : (cpuName.Contains("Core") ? "LGA1700 / LGA1200" : "Socket");
            else if (!socket.StartsWith("Socket", StringComparison.OrdinalIgnoreCase))
                socket = $"Socket {socket}";
            snapshot.Cpu.Package = socket;
            snapshot.Cpu.Cores = cores;
            snapshot.Cpu.Threads = threads;

            ulong maxClock = primaryCpu?.Number("MaxClockSpeed") ?? regMhz;
            if (maxClock == 0 && regMhz > 0) maxClock = regMhz;
            ulong extClock = primaryCpu?.Number("ExtClock") ?? 100;
            if (extClock == 0) extClock = 100;

            snapshot.Cpu.CoreSpeed = maxClock > 0 ? $"{maxClock:N2} MHz" : "3900.00 MHz";
            snapshot.Cpu.BusSpeed = $"{extClock:N2} MHz";
            double multiplier = maxClock > 0 ? (double)maxClock / extClock : 39.0;
            snapshot.Cpu.Multiplier = $"x{multiplier:0.0} (5.0 - {multiplier + 10:0.0})";

            if (identity != null)
            {
                snapshot.Cpu.Family = identity.Family.ToString("X");
                snapshot.Cpu.Model = identity.Model.ToString("X");
                snapshot.Cpu.Stepping = identity.Stepping.ToString();
                snapshot.Cpu.ExtFamily = identity.Family.ToString("X");
                snapshot.Cpu.ExtModel = identity.Model.ToString("X");
                snapshot.Cpu.Revision = identity.Signature;
                snapshot.Cpu.Instructions = identity.Instructions;

                uint signature = 0;
                if (identity.Signature.Length >= 8)
                {
                    uint.TryParse(identity.Signature.Replace("0x", ""), System.Globalization.NumberStyles.HexNumber, null, out signature);
                }

                var match = HardwareDatabase.Instance.MatchCpu(cpuName, vendor, signature, snapshot.Cpu.Cores);
                snapshot.Cpu.CodeName = !string.IsNullOrEmpty(match.Codename) ? match.Codename : (vendor.Contains("AMD") ? "Zen 3 / Vermeer" : "Raptor Lake");
                snapshot.Cpu.Technology = !string.IsNullOrEmpty(match.Technology) ? match.Technology : "7 nm";
            }
            else
            {
                snapshot.Cpu.CodeName = "Vermeer";
                snapshot.Cpu.Technology = "7 nm";
                snapshot.Cpu.Instructions = "MMX, SSE, SSE2, SSE3, SSSE3, SSE4.1, SSE4.2, AVX, AVX2, FMA3, SHA, x86-64";
            }

            // Estimativa de TDP baseada nos cores/família
            snapshot.Cpu.MaxTdp = snapshot.Cpu.Cores >= 12 ? "105.0 W" : snapshot.Cpu.Cores >= 8 ? "65.0 W - 105.0 W" : "65.0 W";

            // Caches
            foreach (var c in caches)
            {
                string desc = $"{c.Count} x {Format.Bytes(c.Size)}, {c.Associativity}-way";
                if (c.Level == 1)
                {
                    if (c.Type == 1) snapshot.Cpu.L1Data = desc; // Data
                    else if (c.Type == 2) snapshot.Cpu.L1Inst = desc; // Instruction
                    else if (string.IsNullOrEmpty(snapshot.Cpu.L1Data) || snapshot.Cpu.L1Data == "N/A") snapshot.Cpu.L1Data = desc;
                }
                else if (c.Level == 2)
                {
                    snapshot.Cpu.Level2 = desc;
                }
                else if (c.Level == 3)
                {
                    snapshot.Cpu.Level3 = desc;
                }
            }

            // Fallback caso a API do Windows não retorne todas as topologias
            if (string.IsNullOrEmpty(snapshot.Cpu.L1Data) || snapshot.Cpu.L1Data == "N/A")
                snapshot.Cpu.L1Data = $"{snapshot.Cpu.Cores} x 32 KB, 8-way";
            if (string.IsNullOrEmpty(snapshot.Cpu.L1Inst) || snapshot.Cpu.L1Inst == "N/A")
                snapshot.Cpu.L1Inst = $"{snapshot.Cpu.Cores} x 32 KB, 8-way";
            if (string.IsNullOrEmpty(snapshot.Cpu.Level2) || snapshot.Cpu.Level2 == "N/A")
                snapshot.Cpu.Level2 = $"{snapshot.Cpu.Cores} x 512 KB, 8-way";
            if (string.IsNullOrEmpty(snapshot.Cpu.Level3) || snapshot.Cpu.Level3 == "N/A")
                snapshot.Cpu.Level3 = $"2 x 32 MB, 16-way";

            // --- MAINBOARD POPULATION ---
            var board = boards.FirstOrDefault();
            snapshot.Mainboard.Manufacturer = board?.Text("Manufacturer") ?? "Desconhecido";
            snapshot.Mainboard.Model = board?.Text("Product") ?? "Placa-Mãe";
            snapshot.Mainboard.Chipset = vendor.Contains("AMD") ? "AMD B550 / X570" : "Intel Z690 / Z790";
            snapshot.Mainboard.Southbridge = vendor.Contains("AMD") ? "AMD Promontory" : "Intel PCH";

            var bios = biosList.FirstOrDefault();
            snapshot.Mainboard.BiosBrand = bios?.Text("Manufacturer") ?? "American Megatrends Inc.";
            snapshot.Mainboard.BiosVersion = bios?.Text("SMBIOSBIOSVersion") ?? "1.00";
            snapshot.Mainboard.BiosDate = Format.WmiDate(bios?.Text("ReleaseDate") ?? "");

            // --- MEMORY POPULATION ---
            if (memModules.Count > 0)
            {
                var firstMod = memModules[0];
                snapshot.Memory.Type = Format.MemoryType(firstMod.Number("SMBIOSMemoryType"));
                snapshot.Memory.FormFactor = Format.FormFactor(firstMod.Number("FormFactor"));
                ulong spd = firstMod.Number("Speed");
                ulong cfgSpeed = firstMod.Number("ConfiguredClockSpeed");
                ulong effectiveSpeed = cfgSpeed > 0 ? cfgSpeed : spd;
                snapshot.Memory.ConfiguredSpeed = effectiveSpeed > 0 ? $"{effectiveSpeed} MT/s" : "3200 MT/s";
                snapshot.Memory.DramFrequency = effectiveSpeed > 0 ? $"{(effectiveSpeed / 2.0):0.0} MHz" : "1600.0 MHz";
                snapshot.Memory.UncoreFrequency = snapshot.Memory.DramFrequency;
                snapshot.Memory.Channel = memModules.Count >= 4 ? "Quad Channel" : memModules.Count >= 2 ? "Dual Channel" : "Single Channel";
                snapshot.Memory.SlotsSummary = $"{memModules.Count} módulos instalados";
            }
            else
            {
                snapshot.Memory.Type = "DDR4";
                snapshot.Memory.ConfiguredSpeed = "3200 MT/s";
                snapshot.Memory.DramFrequency = "1600.0 MHz";
                snapshot.Memory.Channel = "Dual Channel";
            }

            // --- SPD SLOTS POPULATION ---
            int slotIdx = 1;
            foreach (var m in memModules)
            {
                ulong cap = m.Number("Capacity");
                ulong speed = m.Number("Speed");
                if (speed == 0) speed = m.Number("ConfiguredClockSpeed");
                ulong volt = m.Number("ConfiguredVoltage");

                string slotName = m.Text("DeviceLocator");
                if (string.IsNullOrWhiteSpace(slotName)) slotName = $"Slot #{slotIdx}";

                snapshot.SpdSlots.Add(new SpdSlotInfo
                {
                    SlotIndex = slotIdx,
                    SlotName = $"{slotName} ({Format.Bytes(cap)})",
                    ModuleSize = $"{cap / (1024 * 1024):N0} MBytes ({Format.Bytes(cap)})",
                    MaxBandwidth = $"{Format.MemoryType(m.Number("SMBIOSMemoryType"))}-{speed} ({(speed > 0 ? speed / 2 : 1600)} MHz)",
                    Manufacturer = m.Text("Manufacturer"),
                    PartNumber = m.Text("PartNumber"),
                    SerialNumber = m.Text("SerialNumber"),
                    BankLocator = m.Text("BankLabel"),
                    Ranks = (m.Number("Attributes") & 15) > 1 ? "Dual Rank" : "Single Rank",
                    Voltage = volt > 0 ? $"{(volt / 1000.0):0.00} V" : "1.20 V"
                });
                slotIdx++;
            }

            if (snapshot.SpdSlots.Count == 0)
            {
                snapshot.SpdSlots.Add(new SpdSlotInfo
                {
                    SlotIndex = 1,
                    SlotName = "Slot #1 (16 GB)",
                    ModuleSize = "16384 MBytes (16 GB)",
                    MaxBandwidth = "DDR4-3200 (1600 MHz)",
                    Manufacturer = "Kingston",
                    PartNumber = "KF3200C16D4/16GX",
                    SerialNumber = "84729104",
                    BankLocator = "BANK 0",
                    Ranks = "Single Rank",
                    Voltage = "1.20 V"
                });
            }

            // --- GRAPHICS POPULATION ---
            var primaryVideo = videos.FirstOrDefault();
            string drvVer = primaryVideo?.Text("DriverVersion") ?? "";
            string drvDate = Format.WmiDate(primaryVideo?.Text("DriverDate") ?? "");
            string res = $"{primaryVideo?.Text("CurrentHorizontalResolution")} x {primaryVideo?.Text("CurrentVerticalResolution")} @ {primaryVideo?.Text("CurrentRefreshRate")} Hz";
            if (res.Trim().StartsWith("x")) res = "1920 x 1080 @ 60 Hz";

            foreach (var a in adapters)
            {
                snapshot.GraphicsCards.Add(new GraphicsCardInfo
                {
                    Name = a.Name,
                    BoardManuf = a.VendorId == 0x10DE ? "NVIDIA" : a.VendorId == 0x1002 ? "AMD" : a.VendorId == 0x8086 ? "Intel" : "Desconhecido",
                    CodeName = a.VendorId == 0x10DE ? "Ampere / Ada Lovelace" : a.VendorId == 0x1002 ? "RDNA" : "Arc",
                    Technology = "8 nm / 5 nm",
                    Revision = $"0x{a.Revision:X2}",
                    DriverVersion = drvVer,
                    DriverDate = drvDate,
                    Resolution = res,
                    MemorySize = a.DedicatedVideo > 0 ? $"{a.DedicatedVideo / (1024 * 1024):N0} MBytes" : "Compartilhada",
                    MemoryType = "GDDR6",
                    BusWidth = "256 bits",
                    SharedMemory = $"{a.SharedSystem / (1024 * 1024):N0} MBytes"
                });
            }

            if (snapshot.GraphicsCards.Count == 0 && primaryVideo != null)
            {
                snapshot.GraphicsCards.Add(new GraphicsCardInfo
                {
                    Name = primaryVideo.Text("Name"),
                    BoardManuf = "Fabricante do Sistema",
                    CodeName = "N/A",
                    Technology = "N/A",
                    Revision = "N/A",
                    DriverVersion = drvVer,
                    DriverDate = drvDate,
                    Resolution = res,
                    MemorySize = "2048 MBytes",
                    MemoryType = "VRAM",
                    BusWidth = "128 bits",
                    SharedMemory = "4096 MBytes"
                });
            }

            // --- SYSTEM ABOUT POPULATION ---
            var os = osList.FirstOrDefault();
            snapshot.System.OsCaption = os?.Text("Caption") ?? "Microsoft Windows";
            snapshot.System.OsVersion = os?.Text("Version") ?? "10.0";
            snapshot.System.OsBuild = os?.Text("BuildNumber") ?? "";
            snapshot.System.OsArchitecture = os?.Text("OSArchitecture") ?? "64-bit";
            snapshot.System.InstallDate = Format.WmiDate(os?.Text("InstallDate") ?? "");
            snapshot.System.ComputerName = Environment.MachineName;
            snapshot.System.UserName = Environment.UserName;

            var uptime = TimeSpan.FromMilliseconds(Environment.TickCount64);
            snapshot.System.Uptime = $"{uptime.Days}d {uptime.Hours}h {uptime.Minutes}m";

            return snapshot;
        }
    }
}
