using System.Globalization;
using System.Management;
using System.Net.Http;
using System.Text.Json;
using LibreHardwareMonitor.Hardware;

namespace Master.Services.Hardware;

internal static class LiveHardwareSensors
{
    internal static readonly string[] SeriesIds = ["cpu_temperature", "gpu_temperature", "cpu_fan", "gpu_fan", "mobo_fan_cpu", "mobo_fan_sys"];
    private static readonly object Gate = new();
    private static readonly HttpClient LocalMonitor = new(new HttpClientHandler
    {
        UseProxy = false,
        AllowAutoRedirect = false
    }) { Timeout = TimeSpan.FromMilliseconds(900), MaxResponseContentBufferSize = 4 * 1024 * 1024 };
    private static long _nextRead;
    private static bool _reading;
    private static Reading[] _snapshot = [];
    private static GameComponentSnapshot? _gameSensors;
    private static long _gameSensorsUntil;
    private static Computer? _computer;
    private static long _nextComputerOpen;
    private const string BoardFanPrefix = "mobo_fan:";

    private enum Group { Cpu, Gpu, System }
    private enum Metric { Fan, Temperature }
    private readonly record struct Reading(string Name, Group Group, Metric Metric, float Value, string Identifier = "");

    internal static bool IsBoardFan(string id) => id.StartsWith(BoardFanPrefix, StringComparison.Ordinal);

    internal static bool Handles(string id) => id is "cpu_temp" or "gpu_temp" or "gpu_fan_speed" ||
        Array.IndexOf(SeriesIds, id) >= 0 || IsBoardFan(id);

    internal static SensorDefinition[] GetBoardFanSensors()
    {
        Reading[] snapshot;
        lock (Gate) snapshot = _snapshot;
        return snapshot.Where(IsBoardFanReading)
            .DistinctBy(reading => reading.Identifier)
            .Select(reading => new SensorDefinition
            {
                Id = BoardFanPrefix + reading.Identifier, Name = reading.Name, Category = "Motherboard",
                Unit = "RPM", MaxScale = 5000f
            }).ToArray();
    }

    internal static float? GetValue(string id)
    {
        var matches = GetReadings(id);
        if (matches.Length == 0) return null;
        return matches[0].Metric == Metric.Fan ? matches[0].Value : matches.Max(reading => reading.Value);
    }

    internal static GameComponentSnapshot? GetGameSensors()
    {
        lock (Gate)
        {
            long now = Environment.TickCount64;
            if (now >= _gameSensorsUntil) _nextRead = 0;
            _gameSensorsUntil = now + 5000;
            QueueRead(now);
            return _gameSensors;
        }
    }

    internal static string GetText(string id)
    {
        var readings = GetReadings(id);
        bool fan = id.Contains("fan", StringComparison.Ordinal);
        if (readings.Length == 0) return fan ? "RPM indisponível" : "Temperatura indisponível";
        if (!fan) return $"{readings.Max(reading => reading.Value):0.#} °C";
        if (readings.Length == 1) return $"{readings[0].Value:0} RPM";
        return string.Join(" · ", readings.Select(reading => $"{reading.Name}: {reading.Value:0} RPM"));
    }

    private static Reading[] GetReadings(string id)
    {
        Reading[] snapshot;
        lock (Gate)
        {
            QueueRead(Environment.TickCount64);
            snapshot = _snapshot;
        }
        if (IsBoardFan(id))
            return snapshot.Where(reading => IsBoardFanReading(reading) &&
                reading.Identifier == id[BoardFanPrefix.Length..]).ToArray();

        var group = id.StartsWith("gpu_", StringComparison.Ordinal) ? Group.Gpu :
            id == "mobo_fan_sys" ? Group.System : Group.Cpu;
        var metric = id.Contains("fan", StringComparison.Ordinal) ? Metric.Fan : Metric.Temperature;
        var matches = snapshot.Where(reading => reading.Group == group && reading.Metric == metric).ToArray();
        if (metric == Metric.Fan) return matches;
        var preferred = matches.Where(reading => group == Group.Cpu
            ? reading.Name.Contains("Package", StringComparison.OrdinalIgnoreCase) ||
                reading.Name.Contains("Tctl", StringComparison.OrdinalIgnoreCase)
            : !reading.Name.Contains("Hot Spot", StringComparison.OrdinalIgnoreCase) &&
                !reading.Name.Contains("Junction", StringComparison.OrdinalIgnoreCase)).ToArray();
        return preferred.Length > 0 ? preferred : matches;
    }

    private static void QueueRead(long now)
    {
        if (_reading || now < _nextRead) return;
        _reading = true;
        _ = Task.Run(Read);
    }

    private static bool IsBoardFanReading(Reading reading) => reading.Metric == Metric.Fan &&
        reading.Group != Group.Gpu && reading.Identifier.Length > 0;

    private static async Task Read()
    {
        List<Reading> readings = [];
        GameComponentSnapshot? gameSensors = null;
        try
        {
            readings = ReadLocalHardware(out gameSensors);
            if (NeedsBoardReadings()) MergeMissing(readings, await ReadLocalWebMonitor().ConfigureAwait(false));
            if (NeedsBoardReadings()) MergeMissing(readings, ReadWmi(@"root\LibreHardwareMonitor"));
            if (NeedsBoardReadings()) MergeMissing(readings, ReadWmi(@"root\OpenHardwareMonitor"));

            bool needsGpuFan = Missing(Group.Gpu, Metric.Fan);
            bool needsGpuTemp = Missing(Group.Gpu, Metric.Temperature);

            bool Missing(Group group, Metric metric) =>
                !readings.Any(reading => reading.Group == group && reading.Metric == metric);
            bool NeedsBoardReadings() =>
                Missing(Group.Cpu, Metric.Temperature) || Missing(Group.Cpu, Metric.Fan) || Missing(Group.System, Metric.Fan);
            if (needsGpuFan || needsGpuTemp)
            {
                foreach (var gpu in GpuTelemetryReader.Read())
                {
                    if (needsGpuFan && gpu.Rpm is float rpm) readings.Add(new Reading(gpu.Name, Group.Gpu, Metric.Fan, rpm));
                    if (needsGpuTemp && gpu.Celsius is float degrees)
                        readings.Add(new Reading(gpu.Name, Group.Gpu, Metric.Temperature, degrees));
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[LiveHardwareSensors] {ex.Message}");
        }
        finally
        {
            lock (Gate)
            {
                _snapshot = readings.ToArray();
                _gameSensors = gameSensors;
                _nextRead = Environment.TickCount64 + 2000;
                _reading = false;
            }
        }
    }

    private static List<Reading> ReadLocalHardware(out GameComponentSnapshot? gameSensors)
    {
        gameSensors = null;
        var readings = new List<Reading>();
        if (_computer == null && Environment.TickCount64 < _nextComputerOpen) return readings;

        try
        {
            bool enableGameSensors;
            lock (Gate) enableGameSensors = Environment.TickCount64 < _gameSensorsUntil;
            if (_computer == null)
            {
                _computer = new Computer { IsCpuEnabled = true, IsMotherboardEnabled = true, IsGpuEnabled = enableGameSensors };
                _computer.Open();
            }
            else if (_computer.IsGpuEnabled != enableGameSensors) _computer.IsGpuEnabled = enableGameSensors;
            foreach (var hardware in _computer.Hardware) Collect(hardware);
            if (enableGameSensors) gameSensors = GameComponentSensors.Read(_computer.Hardware);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[LiveHardwareSensors] LibreHardwareMonitor: {ex.Message}");
            try { _computer?.Close(); } catch { }
            _computer = null;
            _nextComputerOpen = Environment.TickCount64 + 30_000;
        }
        return readings;

        void Collect(IHardware hardware)
        {
            try { hardware.Update(); }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LiveHardwareSensors] {hardware.Name}: {ex.Message}");
                return;
            }

            foreach (var sensor in hardware.Sensors)
            {
                if (sensor.SensorType is not (SensorType.Fan or SensorType.Temperature) || sensor.Value is not float value)
                    continue;

                Add(readings, sensor.Name, sensor.Identifier.ToString(),
                    sensor.SensorType == SensorType.Fan ? Metric.Fan : Metric.Temperature, value);
            }
            foreach (var subHardware in hardware.SubHardware) Collect(subHardware);
        }
    }

    private static void MergeMissing(List<Reading> readings, List<Reading> fallback)
    {
        var available = readings.Select(reading => (reading.Group, reading.Metric)).ToHashSet();
        foreach (var reading in fallback)
        {
            if (available.Contains((reading.Group, reading.Metric))) continue;
            int sameFan = IsBoardFanReading(reading)
                ? readings.FindIndex(current => IsBoardFanReading(current) && current.Identifier == reading.Identifier)
                : -1;
            if (sameFan < 0) readings.Add(reading);
            else if (reading.Group == Group.Cpu) readings[sameFan] = reading;
        }
    }

    private static async Task<List<Reading>> ReadLocalWebMonitor()
    {
        var readings = new List<Reading>();
        try
        {
            string json = await LocalMonitor.GetStringAsync("http://localhost:8085/data.json").ConfigureAwait(false);
            using var document = JsonDocument.Parse(json);
            ReadJsonNode(document.RootElement, readings);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException) { }
        return readings;
    }

    private static void ReadJsonNode(JsonElement node, List<Reading> readings)
    {
        if (node.ValueKind != JsonValueKind.Object) return;
        string id = ReadText("SensorId");
        bool fan = id.Contains("/fan/", StringComparison.OrdinalIgnoreCase);
        if (fan || id.Contains("/temperature/", StringComparison.OrdinalIgnoreCase))
        {
            string name = ReadText("Text");
            float? value = null;
            if (node.TryGetProperty("RawValue", out var raw) && raw.ValueKind == JsonValueKind.Number)
            {
                if (raw.TryGetSingle(out float measured)) value = measured;
            }
            else
            {
                string text = ReadText("Value").Trim();
                string unit = fan ? "RPM" : "°C";
                if (text.EndsWith(unit, StringComparison.OrdinalIgnoreCase))
                {
                    var amount = text[..^unit.Length].Trim();
                    if (float.TryParse(amount, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed) ||
                        float.TryParse(amount, NumberStyles.Float, CultureInfo.CurrentCulture, out parsed))
                        value = parsed;
                }
            }
            if (value is float result) Add(readings, name, id, fan ? Metric.Fan : Metric.Temperature, result);
        }

        if (node.TryGetProperty("Children", out var children) && children.ValueKind == JsonValueKind.Array)
            foreach (var child in children.EnumerateArray()) ReadJsonNode(child, readings);

        string ReadText(string key) => node.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? "" : "";
    }

    private static List<Reading> ReadWmi(string scope)
    {
        var readings = new List<Reading>();
        try
        {
            using var search = new ManagementObjectSearcher(scope,
                "SELECT Name, Identifier, Value, SensorType FROM Sensor WHERE SensorType = 'Fan' OR SensorType = 'Temperature'");
            using var sensors = search.Get();
            foreach (ManagementObject sensor in sensors)
            {
                using (sensor)
                {
                    if (sensor["Value"] is float value)
                        Add(readings, sensor["Name"] as string ?? "", sensor["Identifier"] as string ?? "",
                            (string?)sensor["SensorType"] == "Fan" ? Metric.Fan : Metric.Temperature, value);
                }
            }
        }
        catch (Exception ex) when (ex is ManagementException or UnauthorizedAccessException or
            PlatformNotSupportedException or System.Runtime.InteropServices.COMException)
        {
            System.Diagnostics.Debug.WriteLine($"[LiveHardwareSensors] {scope}: {ex.Message}");
        }
        return readings;
    }

    private static void Add(List<Reading> readings, string name, string id, Metric metric, float value)
    {
        if (!float.IsFinite(value) || value < 0 || value > (metric == Metric.Fan ? 50_000 : 150)) return;
        bool cpuId = id.StartsWith("/cpu", StringComparison.OrdinalIgnoreCase) ||
            id.StartsWith("/amdcpu", StringComparison.OrdinalIgnoreCase) ||
            id.StartsWith("/intelcpu", StringComparison.OrdinalIgnoreCase);
        string hardwareType = id.Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";
        bool isGpu = hardwareType.Contains("gpu", StringComparison.OrdinalIgnoreCase);
        bool isCpuFan = metric == Metric.Fan && name.Contains("CPU", StringComparison.OrdinalIgnoreCase) &&
            !name.Contains("Pump", StringComparison.OrdinalIgnoreCase);
        bool isCpuSocket = metric == Metric.Temperature &&
            (hardwareType is "lpc" or "motherboard" or "ec") &&
            (name.Equals("CPU", StringComparison.OrdinalIgnoreCase) ||
                name.Equals("CPU Socket", StringComparison.OrdinalIgnoreCase) ||
                name.Equals("CPU (Socket)", StringComparison.OrdinalIgnoreCase));
        Group group = isGpu ? Group.Gpu : cpuId || isCpuFan || isCpuSocket ? Group.Cpu : Group.System;
        if (metric == Metric.Temperature && (group == Group.System || value == 0 ||
            name.Contains("Memory", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("VRM", StringComparison.OrdinalIgnoreCase))) return;
        readings.Add(new Reading(string.IsNullOrWhiteSpace(name) ? id : name, group, metric, value, id));
    }
}
