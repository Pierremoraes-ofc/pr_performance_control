using System.Globalization;
using LibreHardwareMonitor.Hardware;
using LibreHardwareMonitor.Hardware.Gpu;

namespace Master.Services.Hardware;

internal sealed record GameCpuSensors(double? Temperature, double? Load, double? ClockMHz, double? PowerWatts);
internal sealed record GameFanSensors(double? Rpm, double? Percent);
internal sealed record GameGpuSensors(string Name, uint VendorId, uint? DeviceId, double? Temperature, double? HotSpot,
    double? Load, double? CoreClockMHz, double? MemoryClockMHz, double? PowerWatts, double? PowerPercent,
    double? Voltage, GameFanSensors[] Fans);
internal sealed record GameComponentSnapshot(GameCpuSensors? Cpu, GameGpuSensors[] Graphics);

internal static class GameComponentSensors
{
    public static GameComponentSnapshot Read(IEnumerable<IHardware> hardware)
    {
        GameCpuSensors? cpu = null;
        var graphics = new List<GameGpuSensors>();
        Dictionary<string, double>? nvidiaLimits = null;
        foreach (var device in hardware)
        {
            var sensors = device.Sensors.Where(sensor => sensor.Value is float value && float.IsFinite(value)).ToArray();
            double? Find(SensorType type, params string[] names)
            {
                foreach (string name in names)
                    if (sensors.FirstOrDefault(sensor => sensor.SensorType == type &&
                        sensor.Name.Equals(name, StringComparison.OrdinalIgnoreCase))?.Value is float value) return value;
                return null;
            }

            if (device.HardwareType == HardwareType.Cpu)
            {
                var clocks = sensors.Where(sensor => sensor.SensorType == SensorType.Clock &&
                    sensor.Name.StartsWith("Core #", StringComparison.OrdinalIgnoreCase) &&
                    !sensor.Name.Contains("Effective", StringComparison.OrdinalIgnoreCase));
                cpu ??= new GameCpuSensors(
                    Find(SensorType.Temperature, "CPU Package", "Core (Tctl/Tdie)", "Core (Tdie)", "Core (Tctl)", "Core Max"),
                    Find(SensorType.Load, "CPU Total"),
                    Find(SensorType.Clock, "Cores (Average)") ?? clocks.Select(sensor => (double?)sensor.Value).Average(),
                    Find(SensorType.Power, "CPU Package", "Package"));
                continue;
            }

            uint vendor = device.HardwareType switch
            {
                HardwareType.GpuAmd => 0x1002,
                HardwareType.GpuNvidia => 0x10de,
                HardwareType.GpuIntel => 0x8086,
                _ => 0
            };
            if (vendor == 0) continue;
            uint? deviceId = null;
            if (device is GenericGpu gpu && gpu.DeviceId is string id)
            {
                int offset = id.IndexOf("DEV_", StringComparison.OrdinalIgnoreCase);
                if (offset >= 0 && id.Length >= offset + 8 && uint.TryParse(id.AsSpan(offset + 4, 4),
                    NumberStyles.HexNumber, null, out uint code)) deviceId = code;
            }

            var fans = sensors.Where(sensor => sensor.SensorType == SensorType.Fan).OrderBy(sensor => sensor.Index).ToArray();
            var controls = sensors.Where(sensor => sensor.SensorType == SensorType.Control &&
                (sensor.Name.Contains("Fan", StringComparison.OrdinalIgnoreCase) || fans.Any(fan => fan.Name == sensor.Name)))
                .OrderBy(sensor => sensor.Index).ToArray();
            var fanReadings = fans.Length == 1 && controls.Length == 1
                ? [new GameFanSensors(fans[0].Value, controls[0].Value)]
                : fans.Select(sensor => sensor.Index).Union(controls.Select(sensor => sensor.Index)).Order().Select(index =>
                    new GameFanSensors(fans.FirstOrDefault(sensor => sensor.Index == index)?.Value,
                        controls.FirstOrDefault(sensor => sensor.Index == index)?.Value)).ToArray();

            double? power = Find(SensorType.Power, "GPU Package", "GPU Total", "GPU Board Power");
            double? limit = Find(SensorType.Power, "GPU Power Limit", "Power Limit");
            if (limit == null && power.HasValue && vendor == 0x10de)
            {
                nvidiaLimits ??= GpuTelemetryReader.ReadNvidiaPowerLimits();
                if (nvidiaLimits.TryGetValue(device.Name, out double watts)) limit = watts;
            }
            double? percent = Find(SensorType.Load, "GPU Power", "GPU Power %") ?? (limit > 0 ? power / limit * 100 : null);
            graphics.Add(new GameGpuSensors(device.Name, vendor, deviceId,
                Find(SensorType.Temperature, "GPU Core"), Find(SensorType.Temperature, "GPU Hot Spot"),
                Find(SensorType.Load, "GPU Core", "GPU Total"), Find(SensorType.Clock, "GPU Core", "GPU Graphics"),
                Find(SensorType.Clock, "GPU Memory"), power, percent, Find(SensorType.Voltage, "GPU Core Voltage", "GPU Core"), fanReadings));
        }
        return new GameComponentSnapshot(cpu, graphics.ToArray());
    }
}
