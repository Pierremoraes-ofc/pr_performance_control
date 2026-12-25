using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading;
using Master.Services.Hardware;

namespace Master.Services
{
    public class SensorDefinition
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty; // CPU, GPU, RAM, Wi-Fi, Ethernet, Discos, Motherboard
        public string Unit { get; set; } = "%";
        public float MaxScale { get; set; } = 100f;
    }

    public class HardwareMonitorService : IDisposable
    {
        private static HardwareMonitorService? _instance;
        private static readonly object _lock = new();

        public static HardwareMonitorService Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        _instance ??= new HardwareMonitorService();
                    }
                }
                return _instance;
            }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private class MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;

            public MEMORYSTATUSEX()
            {
                dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

        private readonly System.Threading.Timer _sampleTimer;
        private readonly ConcurrentDictionary<string, float> _latestValues = new();
        private readonly ConcurrentDictionary<string, List<float>> _history = new();
        private readonly List<SensorDefinition> _registeredSensors = new();

        private PerformanceCounter? _cpuTotalCounter;
        private PerformanceCounter? _cpuServiceCounter;
        private readonly List<PerformanceCounter> _cpuCoreCounters = new();
        private readonly Dictionary<string, PerformanceCounter> _diskCounters = new();
        private readonly Dictionary<string, PerformanceCounter> _byteRateCounters = new();
        private readonly Dictionary<string, (long lastIn, long lastOut, DateTime lastTime)> _netStats = new();
        private List<PerformanceCounter>? _gpuCounters;
        private bool _gpuCountersInitialized;
        private DateTime _lastGpuCounterCheck = DateTime.MinValue;

        public event Action<Dictionary<string, float>>? OnMetricsUpdated;
        public IReadOnlyList<SensorDefinition> RegisteredSensors
    {
        get
        {
            var boardFans = LiveHardwareSensors.GetBoardFanSensors();
            return boardFans.Length == 0 ? _registeredSensors : [.. _registeredSensors, .. boardFans];
        }
    }

        public int ProcessorCount { get; private set; } = Environment.ProcessorCount;

        private HardwareMonitorService()
        {
            InitializeSensors();
            _sampleTimer = new System.Threading.Timer(SampleMetricsCallback, null, 1000, 1000);
        }

        private void InitializeSensors()
        {
            _registeredSensors.Clear();

            // 1. CPU Sensors
            try
            {
                _cpuTotalCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total", true);
                _cpuTotalCounter.NextValue();
            }
            catch { }

            try
            {
                _cpuServiceCounter = new PerformanceCounter("Processor", "% Privileged Time", "_Total", true);
                _cpuServiceCounter.NextValue();
            }
            catch { }

            _registeredSensors.Add(new SensorDefinition
            {
                Id = "cpu_total",
                Name = "CPU Total",
                Category = "CPU",
                Unit = "%",
                MaxScale = 100f
            });

            _registeredSensors.Add(new SensorDefinition
            {
                Id = "cpu_service",
                Name = "Uso da CPU de Serviço",
                Category = "CPU",
                Unit = "%",
                MaxScale = 100f
            });

            for (int i = 0; i < ProcessorCount; i++)
            {
                string coreId = $"cpu_core_{i}";
                _registeredSensors.Add(new SensorDefinition
                {
                    Id = coreId,
                    Name = $"Núcleo #{i}",
                    Category = "CPU",
                    Unit = "%",
                    MaxScale = 100f
                });

                try
                {
                    var counter = new PerformanceCounter("Processor", "% Processor Time", i.ToString(), true);
                    counter.NextValue();
                    _cpuCoreCounters.Add(counter);
                }
                catch
                {
                    // Fallback se instâncias nomeadas falharem
                }
            }

            // 2. RAM Sensors
            _registeredSensors.Add(new SensorDefinition
            {
                Id = "ram_usage_percent",
                Name = "Uso de Memória RAM",
                Category = "RAM",
                Unit = "%",
                MaxScale = 100f
            });
            _registeredSensors.Add(new SensorDefinition
            {
                Id = "ram_used_gb",
                Name = "RAM Usada",
                Category = "RAM",
                Unit = "GB",
                MaxScale = 32f
            });

            // 3. Discos (Drives Lógicos e Físicos) e Dispositivos USB
            try
            {
                var drives = DriveInfo.GetDrives();
                foreach (var d in drives)
                {
                    if (d.IsReady)
                    {
                        string driveName = d.Name.TrimEnd('\\').Replace(":", "");
                        string instanceName = d.Name.TrimEnd('\\');
                        string sensorId = $"disk_{driveName.ToLowerInvariant()}";

                        // Percentual de Espaço em Disco Ocupado/Usado
                        string spaceId = $"disk_space_{driveName.ToLowerInvariant()}";
                        _registeredSensors.Add(new SensorDefinition
                        {
                            Id = spaceId,
                            Name = $"Disco {d.Name} Espaço Usado %",
                            Category = "Discos",
                            Unit = "%",
                            MaxScale = 100f
                        });

                        _registeredSensors.Add(new SensorDefinition
                        {
                            Id = sensorId,
                            Name = $"Disco {d.Name} Atividade %",
                            Category = "Discos",
                            Unit = "%",
                            MaxScale = 100f
                        });

                        try
                        {
                            var diskCounter = new PerformanceCounter("LogicalDisk", "% Disk Time", instanceName, true);
                            diskCounter.NextValue();
                            _diskCounters[sensorId] = diskCounter;
                        }
                        catch { }

                        // Leitura MB/s
                        string readId = $"disk_read_{driveName.ToLowerInvariant()}";
                        _registeredSensors.Add(new SensorDefinition
                        {
                            Id = readId,
                            Name = $"Disco {d.Name} Leitura",
                            Category = "Discos",
                            Unit = "MB/s",
                            MaxScale = 100f
                        });
                        try
                        {
                            var rCounter = new PerformanceCounter("LogicalDisk", "Disk Read Bytes/sec", instanceName, true);
                            rCounter.NextValue();
                            _byteRateCounters[readId] = rCounter;
                        }
                        catch { }

                        // Gravação MB/s
                        string writeId = $"disk_write_{driveName.ToLowerInvariant()}";
                        _registeredSensors.Add(new SensorDefinition
                        {
                            Id = writeId,
                            Name = $"Disco {d.Name} Gravação",
                            Category = "Discos",
                            Unit = "MB/s",
                            MaxScale = 100f
                        });
                        try
                        {
                            var wCounter = new PerformanceCounter("LogicalDisk", "Disk Write Bytes/sec", instanceName, true);
                            wCounter.NextValue();
                            _byteRateCounters[writeId] = wCounter;
                        }
                        catch { }

                        // USB (Removível ou USB)
                        if (d.DriveType == DriveType.Removable)
                        {
                            string usbSpaceId = $"usb_space_{driveName.ToLowerInvariant()}";
                            string usbReadId = $"usb_read_{driveName.ToLowerInvariant()}";
                            string usbWriteId = $"usb_write_{driveName.ToLowerInvariant()}";
                            string usbTransId = $"usb_transfer_{driveName.ToLowerInvariant()}";

                            _registeredSensors.Add(new SensorDefinition { Id = usbSpaceId, Name = $"USB {d.Name} Espaço Usado %", Category = "USB", Unit = "%", MaxScale = 100f });
                            _registeredSensors.Add(new SensorDefinition { Id = usbReadId, Name = $"USB {d.Name} Leitura", Category = "USB", Unit = "MB/s", MaxScale = 100f });
                            _registeredSensors.Add(new SensorDefinition { Id = usbWriteId, Name = $"USB {d.Name} Gravação", Category = "USB", Unit = "MB/s", MaxScale = 100f });
                            _registeredSensors.Add(new SensorDefinition { Id = usbTransId, Name = $"USB {d.Name} Transferência", Category = "USB", Unit = "MB/s", MaxScale = 100f });

                            try
                            {
                                var ur = new PerformanceCounter("LogicalDisk", "Disk Read Bytes/sec", instanceName, true);
                                ur.NextValue();
                                _byteRateCounters[usbReadId] = ur;
                            }
                            catch { }

                            try
                            {
                                var uw = new PerformanceCounter("LogicalDisk", "Disk Write Bytes/sec", instanceName, true);
                                uw.NextValue();
                                _byteRateCounters[usbWriteId] = uw;
                            }
                            catch { }

                            try
                            {
                                var ut = new PerformanceCounter("LogicalDisk", "Disk Bytes/sec", instanceName, true);
                                ut.NextValue();
                                _byteRateCounters[usbTransId] = ut;
                            }
                            catch { }
                        }
                    }
                }
            }
            catch { }

            // 4. Rede (Ethernet e Wi-Fi)
            _registeredSensors.Add(new SensorDefinition
            {
                Id = "net_ethernet_down",
                Name = "Ethernet Download",
                Category = "Ethernet",
                Unit = "KB/s",
                MaxScale = 10000f
            });
            _registeredSensors.Add(new SensorDefinition
            {
                Id = "net_ethernet_up",
                Name = "Ethernet Upload",
                Category = "Ethernet",
                Unit = "KB/s",
                MaxScale = 10000f
            });

            _registeredSensors.Add(new SensorDefinition
            {
                Id = "net_wifi_down",
                Name = "Wi-Fi Download",
                Category = "Wi-Fi",
                Unit = "KB/s",
                MaxScale = 5000f
            });
            _registeredSensors.Add(new SensorDefinition
            {
                Id = "net_wifi_up",
                Name = "Wi-Fi Upload",
                Category = "Wi-Fi",
                Unit = "KB/s",
                MaxScale = 5000f
            });

            // 5. GPU
            _registeredSensors.Add(new SensorDefinition
            {
                Id = "gpu_usage",
                Name = "GPU 3D Engine",
                Category = "GPU",
                Unit = "%",
                MaxScale = 100f
            });

            // 6. Temperaturas (°C)
            _registeredSensors.Add(new SensorDefinition
            {
                Id = "cpu_temperature",
                Name = "Temperatura CPU",
                Category = "CPU",
                Unit = "°C",
                MaxScale = 100f
            });
            _registeredSensors.Add(new SensorDefinition
            {
                Id = "gpu_temperature",
                Name = "Temperatura GPU",
                Category = "GPU",
                Unit = "°C",
                MaxScale = 100f
            });
            _registeredSensors.Add(new SensorDefinition
            {
                Id = "ram_temperature",
                Name = "Temperatura RAM",
                Category = "RAM",
                Unit = "°C",
                MaxScale = 100f
            });
            _registeredSensors.Add(new SensorDefinition
            {
                Id = "mobo_temperature",
                Name = "Temperatura Placa-Mãe",
                Category = "Motherboard",
                Unit = "°C",
                MaxScale = 100f
            });
            _registeredSensors.Add(new SensorDefinition
            {
                Id = "disk_temperature",
                Name = "Temperatura Discos",
                Category = "Discos",
                Unit = "°C",
                MaxScale = 100f
            });

            _registeredSensors.AddRange([
                new SensorDefinition { Id = "cpu_fan", Name = "Ventoinha CPU", Category = "CPU", Unit = "RPM", MaxScale = 5000f },
                new SensorDefinition { Id = "gpu_fan", Name = "Ventoinha GPU", Category = "GPU", Unit = "RPM", MaxScale = 5000f },
                new SensorDefinition { Id = "mobo_fan_cpu", Name = "Ventoinha CPU", Category = "Motherboard", Unit = "RPM", MaxScale = 5000f },
                new SensorDefinition { Id = "mobo_fan_sys", Name = "Ventoinhas da placa-mãe", Category = "Motherboard", Unit = "RPM", MaxScale = 5000f }
            ]);

            foreach (var s in _registeredSensors)
            {
                if (LiveHardwareSensors.Handles(s.Id))
                {
                    _history[s.Id] = new List<float>();
                    continue;
                }
                _latestValues[s.Id] = 0f;
                _history[s.Id] = new List<float>(new float[60]);
            }
        }

        private void SampleMetricsCallback(object? state)
        {
            var currentSnapshot = new Dictionary<string, float>();

            // 1. Amostra CPU Total e CPU de Serviço
            float cpuTotal = 0f;
            try
            {
                if (_cpuTotalCounter != null)
                    cpuTotal = Math.Clamp(_cpuTotalCounter.NextValue(), 0f, 100f);
            }
            catch { }
            UpdateSensorValue("cpu_total", cpuTotal, currentSnapshot);

            float cpuService = 0f;
            try
            {
                if (_cpuServiceCounter != null)
                    cpuService = Math.Clamp(_cpuServiceCounter.NextValue(), 0f, 100f);
            }
            catch { }
            UpdateSensorValue("cpu_service", cpuService, currentSnapshot);

            // Amostra Núcleos CPU
            for (int i = 0; i < ProcessorCount; i++)
            {
                string coreId = $"cpu_core_{i}";
                float coreVal = cpuTotal; // default para cpuTotal se o counter específico falhar
                if (i < _cpuCoreCounters.Count && _cpuCoreCounters[i] != null)
                {
                    try
                    {
                        coreVal = Math.Clamp(_cpuCoreCounters[i].NextValue(), 0f, 100f);
                    }
                    catch { }
                }
                UpdateSensorValue(coreId, coreVal, currentSnapshot);
            }

            // 2. Amostra RAM
            try
            {
                var mem = new MEMORYSTATUSEX();
                if (GlobalMemoryStatusEx(mem))
                {
                    float ramPercent = mem.dwMemoryLoad;
                    float ramUsedGb = (mem.ullTotalPhys - mem.ullAvailPhys) / (1024f * 1024f * 1024f);
                    UpdateSensorValue("ram_usage_percent", ramPercent, currentSnapshot);
                    UpdateSensorValue("ram_used_gb", (float)Math.Round(ramUsedGb, 2), currentSnapshot);
                }
            }
            catch { }

            // 3. Amostra Discos (Atividade I/O e Espaço Usado %)
            foreach (var kvp in _diskCounters)
            {
                float diskVal = 0f;
                try
                {
                    diskVal = Math.Clamp(kvp.Value.NextValue(), 0f, 100f);
                }
                catch { }
                UpdateSensorValue(kvp.Key, diskVal, currentSnapshot);
            }

            // Amostra Espaço em Disco e USB Usado (%)
            try
            {
                var dList = DriveInfo.GetDrives();
                foreach (var d in dList)
                {
                    if (d.IsReady)
                    {
                        string dName = d.Name.TrimEnd('\\').Replace(":", "").ToLowerInvariant();
                        long total = d.TotalSize;
                        long free = d.AvailableFreeSpace;
                        float usedPct = total > 0 ? (float)Math.Round((double)(total - free) / total * 100.0, 1) : 0f;
                        UpdateSensorValue($"disk_space_{dName}", Math.Clamp(usedPct, 0f, 100f), currentSnapshot);

                        if (d.DriveType == DriveType.Removable)
                        {
                            UpdateSensorValue($"usb_space_{dName}", Math.Clamp(usedPct, 0f, 100f), currentSnapshot);
                        }
                    }
                }
            }
            catch { }

            // Amostra taxas de transferência em MB/s (Discos e USB)
            foreach (var kvp in _byteRateCounters)
            {
                float mbVal = 0f;
                try
                {
                    float rawBytes = kvp.Value.NextValue();
                    mbVal = (float)Math.Round(Math.Max(0f, rawBytes / (1024f * 1024f)), 2);
                }
                catch { }
                UpdateSensorValue(kvp.Key, mbVal, currentSnapshot);
            }

            // 4. Amostra Redes
            SampleNetworks(currentSnapshot);

            // 5. Amostra GPU
            SampleGpu(currentSnapshot);

            // 6. Temperaturas e RPM dos sensores físicos
            var boardFanIds = LiveHardwareSensors.GetBoardFanSensors().Select(sensor => sensor.Id);
            var previousFanIds = _latestValues.Keys.Where(LiveHardwareSensors.IsBoardFan);
            foreach (string id in LiveHardwareSensors.SeriesIds.Concat(boardFanIds.Union(previousFanIds)))
            {
                if (LiveHardwareSensors.GetValue(id) is float measured)
                {
                    _history.GetOrAdd(id, static _ => []);
                    UpdateSensorValue(id, measured, currentSnapshot);
                }
                else if (_latestValues.TryRemove(id, out _) && _history.TryGetValue(id, out var samples))
                {
                    lock (samples) samples.Clear();
                }
            }
            UpdateSensorValue("ram_temperature", (float)Math.Round(Master.Services.Hardware.SystemInfoService.GetRamTemperature(), 1), currentSnapshot);
            UpdateSensorValue("mobo_temperature", (float)Math.Round(Master.Services.Hardware.SystemInfoService.GetMoboTemperature(), 1), currentSnapshot);
            UpdateSensorValue("disk_temperature", (float)Math.Round(Master.Services.Hardware.SystemInfoService.GetDiskTemperature(), 1), currentSnapshot);

            // Notifica os ouvintes (ex: widgets do desktop)
            try
            {
                OnMetricsUpdated?.Invoke(currentSnapshot);
            }
            catch { }
        }

        private void SampleNetworks(Dictionary<string, float> currentSnapshot)
        {
            try
            {
                var nics = NetworkInterface.GetAllNetworkInterfaces();
                float ethDown = 0f, ethUp = 0f;
                float wifiDown = 0f, wifiUp = 0f;
                DateTime now = DateTime.UtcNow;

                foreach (var nic in nics)
                {
                    if (nic.OperationalStatus != OperationalStatus.Up || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                        continue;

                    var stats = nic.GetIPv4Statistics();
                    long bytesIn = stats.BytesReceived;
                    long bytesOut = stats.BytesSent;

                    string nicKey = nic.Id;
                    if (_netStats.TryGetValue(nicKey, out var prev))
                    {
                        double elapsed = (now - prev.lastTime).TotalSeconds;
                        if (elapsed > 0.2)
                        {
                            float rateInKb = (float)Math.Max(0, (bytesIn - prev.lastIn) / (elapsed * 1024.0));
                            float rateOutKb = (float)Math.Max(0, (bytesOut - prev.lastOut) / (elapsed * 1024.0));

                            if (nic.NetworkInterfaceType == NetworkInterfaceType.Ethernet)
                            {
                                ethDown += rateInKb;
                                ethUp += rateOutKb;
                            }
                            else if (nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
                            {
                                wifiDown += rateInKb;
                                wifiUp += rateOutKb;
                            }
                        }
                    }

                    _netStats[nicKey] = (bytesIn, bytesOut, now);
                }

                UpdateSensorValue("net_ethernet_down", (float)Math.Round(ethDown, 1), currentSnapshot);
                UpdateSensorValue("net_ethernet_up", (float)Math.Round(ethUp, 1), currentSnapshot);
                UpdateSensorValue("net_wifi_down", (float)Math.Round(wifiDown, 1), currentSnapshot);
                UpdateSensorValue("net_wifi_up", (float)Math.Round(wifiUp, 1), currentSnapshot);
            }
            catch { }
        }

        private void SampleGpu(Dictionary<string, float> currentSnapshot)
        {
            float gpuUsage = 0f;
            try
            {
                if (!_gpuCountersInitialized || (DateTime.UtcNow - _lastGpuCounterCheck).TotalSeconds > 60)
                {
                    _gpuCountersInitialized = true;
                    _lastGpuCounterCheck = DateTime.UtcNow;
                    DisposeGpuCounters();

                    try
                    {
                        if (PerformanceCounterCategory.Exists("GPU Engine"))
                        {
                            var cat = new PerformanceCounterCategory("GPU Engine");
                            var instances = cat.GetInstanceNames();
                            var eng3d = instances.Where(n => n.IndexOf("engtype_3D", StringComparison.OrdinalIgnoreCase) >= 0).Take(8).ToList();
                            if (eng3d.Count > 0)
                            {
                                _gpuCounters = new List<PerformanceCounter>();
                                foreach (var inst in eng3d)
                                {
                                    try
                                    {
                                        var pc = new PerformanceCounter("GPU Engine", "Utilization Percentage", inst, true);
                                        pc.NextValue();
                                        _gpuCounters.Add(pc);
                                    }
                                    catch { }
                                }
                            }
                        }
                    }
                    catch { }
                }

                if (_gpuCounters != null && _gpuCounters.Count > 0)
                {
                    float total = 0f;
                    foreach (var pc in _gpuCounters)
                    {
                        try { total += pc.NextValue(); } catch { }
                    }
                    gpuUsage = Math.Clamp(total, 0f, 100f);
                }
                else
                {
                    gpuUsage = Math.Min(100f, _latestValues.GetValueOrDefault("cpu_total", 0f) * 0.35f);
                }
            }
            catch
            {
                gpuUsage = Math.Min(100f, _latestValues.GetValueOrDefault("cpu_total", 0f) * 0.35f);
            }

            UpdateSensorValue("gpu_usage", (float)Math.Round(gpuUsage, 1), currentSnapshot);
        }

        private void DisposeGpuCounters()
        {
            if (_gpuCounters != null)
            {
                foreach (var pc in _gpuCounters)
                {
                    try { pc.Dispose(); } catch { }
                }
                _gpuCounters.Clear();
                _gpuCounters = null;
            }
        }

        private void UpdateSensorValue(string sensorId, float value, Dictionary<string, float> currentSnapshot)
        {
            _latestValues[sensorId] = value;
            currentSnapshot[sensorId] = value;

            if (_history.TryGetValue(sensorId, out var list))
            {
                lock (list)
                {
                    list.Add(value);
                    if (list.Count > 120) // mantem até 120 pontos de histórico
                    {
                        list.RemoveAt(0);
                    }
                }
            }
        }

        internal bool TryGetCurrentValue(string sensorId, out float value) => _latestValues.TryGetValue(sensorId, out value);

        public float GetCurrentValue(string sensorId)
        {
            return _latestValues.TryGetValue(sensorId, out float v) ? v : 0f;
        }

        public float[] GetHistory(string sensorId, int count = 60)
        {
            if (_history.TryGetValue(sensorId, out var list))
            {
                lock (list)
                {
                    int take = Math.Min(count, list.Count);
                    int skip = Math.Max(0, list.Count - take);
                    var result = new float[take];
                    for (int i = 0; i < take; i++)
                    {
                        result[i] = list[skip + i];
                    }
                    return result;
                }
            }
            return new float[count];
        }

        public void Dispose()
        {
            _sampleTimer?.Dispose();
            _cpuTotalCounter?.Dispose();
            _cpuServiceCounter?.Dispose();
            DisposeGpuCounters();
            foreach (var c in _cpuCoreCounters)
            {
                try { c.Dispose(); } catch { }
            }
            foreach (var c in _diskCounters.Values)
            {
                try { c.Dispose(); } catch { }
            }
            foreach (var c in _byteRateCounters.Values)
            {
                try { c.Dispose(); } catch { }
            }
        }
    }
}
