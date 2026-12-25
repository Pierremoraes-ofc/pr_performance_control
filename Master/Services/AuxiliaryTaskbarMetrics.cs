using System.Globalization;
using Master.Models;
using Master.Services.Hardware;
using Kind = Master.Models.AuxiliaryTaskbarItemKind;

namespace Master.Services;

internal sealed record BarMetric(string Id, string Name, string Unit = "", float Scale = 0);

internal static class AuxiliaryTaskbarMetrics
{
    private static readonly BarMetric[] GpuMetrics =
    [
        new("load", "Uso da GPU", "%", 100), new("temp", "Temperatura", "°C"), new("hotspot", "Hot spot", "°C"),
        new("clock", "Clock do núcleo", "MHz"), new("memory", "Clock da memória", "MHz"),
        new("power", "Consumo", "W"), new("limit", "Limite de potência", "%", 100), new("voltage", "Tensão", "V")
    ];

    internal static IReadOnlyList<BarMetric> Choices(AuxiliaryTaskbarItem item)
    {
        if (item.Kind == Kind.Battery) return [new("charge", "Carga da bateria", "%", 100), new("minutes", "Autonomia", "min")];
        if (item.Kind == Kind.Weather) return [new("max", "Máxima", "°C"), new("min", "Mínima", "°C"), new("rain", "Probabilidade de chuva", "%", 100)];
        if (item.Kind == Kind.WindowsControl) return [new("level", "Nível", "%", 100)];
        if (item.Kind == Kind.Clock) return [new("time", "Hora"), new("seconds", "Hora com segundos"), new("date", "Data"), new("weekday", "Dia da semana")];
        var hardware = HardwareMonitorService.Instance.RegisteredSensors.ToArray();
        if (item.Kind == Kind.Widget)
        {
            return (AuxiliaryTaskbarCatalog.Widget(item)?.GetVisibleSeries() ?? []).Where(series => series.SensorId.Length > 0)
                .DistinctBy(series => series.SensorId).Select(series =>
                {
                    var sensor = hardware.FirstOrDefault(candidate => candidate.Id == series.SensorId);
                    return new BarMetric(series.SensorId, string.IsNullOrWhiteSpace(series.Label) ? sensor?.Name ?? series.SensorId : series.Label,
                        sensor?.Unit ?? "", sensor?.Unit == "%" ? 100 : 0);
                }).ToArray();
        }
        if (item.Kind != Kind.Sensor) return [];

        var family = TaskbarHardwareDetails.GroupFor(item.Value);
        string? category = hardware.FirstOrDefault(sensor => sensor.Id == item.Value)?.Category;
        var metrics = hardware.Where(sensor => family switch
        {
            TaskbarHardwareGroup.Fans => sensor.Unit == "RPM",
            TaskbarHardwareGroup.Cpu => sensor.Category == "CPU",
            TaskbarHardwareGroup.Gpu => sensor.Category == "GPU",
            _ => category is "Ethernet" or "Wi-Fi" ? sensor.Category is "Ethernet" or "Wi-Fi" :
                category == null || sensor.Category == category
        }).Select(FromSensor).ToList();
        if (family == TaskbarHardwareGroup.Cpu)
        {
            metrics.Add(new("live:cpu:clock", "Clock atual", "MHz"));
            metrics.Add(new("live:cpu:power", "Consumo do processador", "W"));
        }
        if (family is TaskbarHardwareGroup.Gpu or TaskbarHardwareGroup.Fans)
        {
            var adapters = LiveHardwareSensors.GetGameSensors()?.Graphics ?? [];
            if (family == TaskbarHardwareGroup.Gpu && adapters.Length == 0)
                metrics.AddRange(GpuMetrics.Select(metric => metric with { Id = $"live:0:{metric.Id}" }));
            for (int i = 0; i < adapters.Length; i++)
            {
                var gpu = adapters[i];
                if (family == TaskbarHardwareGroup.Gpu)
                    metrics.AddRange(GpuMetrics.Select(metric => metric with
                    {
                        Id = $"live:{i}:{metric.Id}", Name = $"{gpu.Name} · {metric.Name}"
                    }));
                for (int fan = 0; fan < gpu.Fans.Length; fan++)
                {
                    metrics.Add(new($"live:{i}:rpm:{fan}", $"{gpu.Name} · Ventoinha {fan + 1}", "RPM"));
                    metrics.Add(new($"live:{i}:fan:{fan}", $"{gpu.Name} · Controle da ventoinha {fan + 1}", "%", 100));
                }
            }
            if (family == TaskbarHardwareGroup.Fans)
            {
                metrics.Insert(0, new("live:fans", "Ventoinhas em rotação"));
                metrics.AddRange(LiveHardwareSensors.GetBoardFanSensors().Select(FromSensor));
            }
        }
        return metrics.DistinctBy(metric => metric.Id).ToArray();
    }

    internal static BarMetric FromSensor(SensorDefinition sensor) =>
        new(sensor.Id, sensor.Name, sensor.Unit, sensor.Unit == "%" ? 100 : 0);

    internal static double? LiveValue(string id)
    {
        if (id == "live:fans") return TaskbarHardwareDetails.CountRunningFans();
        var fields = id.Split(':');
        var snapshot = LiveHardwareSensors.GetGameSensors();
        if (snapshot == null || fields.Length < 3) return null;
        if (fields[1] == "cpu") return fields[2] == "clock" ? snapshot.Cpu?.ClockMHz : snapshot.Cpu?.PowerWatts;
        if (!int.TryParse(fields[1], out int index) || index < 0 || index >= snapshot.Graphics.Length) return null;
        var gpu = snapshot.Graphics[index];
        if (fields.Length == 4 && int.TryParse(fields[3], out int fan) && fan >= 0 && fan < gpu.Fans.Length)
            return fields[2] == "rpm" ? gpu.Fans[fan].Rpm : gpu.Fans[fan].Percent;
        return fields[2] switch
        {
            "load" => gpu.Load, "temp" => gpu.Temperature, "hotspot" => gpu.HotSpot, "clock" => gpu.CoreClockMHz,
            "memory" => gpu.MemoryClockMHz, "power" => gpu.PowerWatts, "limit" => gpu.PowerPercent, "voltage" => gpu.Voltage,
            _ => null
        };
    }

    internal static string Format(double? value, string unit)
    {
        if (value is not { } number || !double.IsFinite(number)) return "—";
        var text = number.ToString(unit is "V" or "GB" or "MB/s" or "KB/s" or "B/s" ? "0.##" : "0.#", CultureInfo.CurrentCulture);
        return text + (unit is "" or "%" ? unit : " " + unit);
    }
}
