using System.Globalization;
using Master.Services.Hardware;

namespace Master.Services;

internal enum TaskbarHardwareGroup { Sensor, Cpu, Gpu, Fans }
internal sealed record TaskbarMetric(string Name, string Unit, double? Value, float[] History, float Scale = 0);
internal sealed record TaskbarHardwareSection(string Title, TaskbarMetric[] Metrics, (string Label, string Value)[] Specs);

internal sealed class TaskbarHardwareDetails(string sensorId)
{
    private readonly Dictionary<string, Queue<float>> _liveHistory = new(StringComparer.Ordinal);
    private readonly HardwareMonitorService _hardware = HardwareMonitorService.Instance;
    private Dictionary<string, SensorDefinition> _definitions = new(StringComparer.Ordinal);
    internal TaskbarHardwareGroup Group { get; } = GroupFor(sensorId);

    internal static TaskbarHardwareGroup GroupFor(string id) =>
        LiveHardwareSensors.IsBoardFan(id) || id is "cpu_fan" or "gpu_fan" or "gpu_fan_speed" or "mobo_fan_cpu" or "mobo_fan_sys"
            ? TaskbarHardwareGroup.Fans
            : id.StartsWith("cpu_", StringComparison.Ordinal) ? TaskbarHardwareGroup.Cpu
            : id.StartsWith("gpu_", StringComparison.Ordinal) ? TaskbarHardwareGroup.Gpu : TaskbarHardwareGroup.Sensor;

    internal TaskbarHardwareSection[] Read(SystemInfoSnapshot? system)
    {
        _definitions = _hardware.RegisteredSensors.DistinctBy(sensor => sensor.Id).ToDictionary(sensor => sensor.Id, StringComparer.Ordinal);
        var live = Group == TaskbarHardwareGroup.Sensor ? null : LiveHardwareSensors.GetGameSensors();
        return Group switch
        {
            TaskbarHardwareGroup.Cpu => Cpu(system?.Cpu, live?.Cpu),
            TaskbarHardwareGroup.Gpu => Gpu(system?.GraphicsCards ?? [], live?.Graphics ?? []),
            TaskbarHardwareGroup.Fans => Fans(system?.Mainboard, live?.Graphics ?? []),
            _ => [new("Leitura em tempo real", [Metric(sensorId)], [])]
        };
    }

    internal static int CountRunningFans()
    {
        var board = LiveHardwareSensors.GetBoardFanSensors();
        int running = board.Count(fan => LiveHardwareSensors.GetValue(fan.Id) is > 0);
        if (board.Length == 0 && LiveHardwareSensors.GetValue("cpu_fan") is > 0) running++;
        if (LiveHardwareSensors.GetValue("gpu_fan") is > 0) running++;
        return running;
    }

    private TaskbarHardwareSection[] Cpu(CpuTabInfo? cpu, GameCpuSensors? live)
    {
        var sections = new List<TaskbarHardwareSection>
        {
            new("Leituras em tempo real",
            [
                Metric("cpu_total", "Uso total"), Metric("cpu_service", "Uso em modo privilegiado"),
                ReadOrSample("cpu_temperature", "Temperatura", "°C", live?.Temperature),
                Sample("cpu.clock", "Clock atual", "MHz", live?.ClockMHz), Sample("cpu.power", "Consumo", "W", live?.PowerWatts),
                Metric("cpu_fan", "Ventoinha CPU")
            ], [])
        };
        if (cpu != null)
        {
            sections.Add(new("Dados do processador", [],
            [
                ("Modelo", cpu.ProcessorName), ("Codinome", cpu.CodeName), ("Soquete", cpu.Package),
                ("Núcleos / threads", cpu.Cores > 0 && cpu.Threads > 0 ? $"{cpu.Cores} / {cpu.Threads}" : ""),
                ("Tecnologia", cpu.Technology), ("Clock de referência", cpu.CoreSpeed), ("Clock de barramento", cpu.BusSpeed),
                ("TDP", cpu.MaxTdp), ("Família / modelo", Join(cpu.Family, cpu.Model)), ("Revisão", cpu.Revision),
                ("Cache L1 de dados", cpu.L1Data), ("Cache L1 de instruções", cpu.L1Inst),
                ("Cache L2", cpu.Level2), ("Cache L3", cpu.Level3), ("Instruções", cpu.Instructions)
            ]));
        }
        var cores = _definitions.Values.Where(sensor => sensor.Id.StartsWith("cpu_core_", StringComparison.Ordinal))
            .Select(sensor => Metric(sensor.Id)).ToArray();
        if (cores.Length > 0) sections.Add(new("Uso por processador lógico", cores, []));
        return sections.ToArray();
    }

    private TaskbarHardwareSection[] Gpu(IReadOnlyList<GraphicsCardInfo> cards, GameGpuSensors[] live)
    {
        var sections = new List<TaskbarHardwareSection> { new("Atividade gráfica", [Metric("gpu_usage", "Uso 3D do sistema")], []) };
        var match = cards.Count == 1 && live.Length == 1 ? live[0] : null;
        var seen = new HashSet<GameGpuSensors>();
        foreach (var card in cards)
        {
            var sensors = match ?? live.FirstOrDefault(candidate => !seen.Contains(candidate) &&
                string.Equals(candidate.Name.Trim(), card.Name.Trim(), StringComparison.OrdinalIgnoreCase));
            if (sensors != null) seen.Add(sensors);
            sections.Add(new(card.Name, GpuMetrics(sensors, Array.IndexOf(live, sensors)),
            [
                ("Fabricante", card.BoardManuf), ("Codinome", card.CodeName), ("Tecnologia", card.Technology),
                ("Revisão", card.Revision), ("Driver", card.DriverVersion), ("Data do driver", card.DriverDate),
                ("VRAM", card.MemorySize), ("Tipo de memória", card.MemoryType), ("Barramento da memória", card.BusWidth),
                ("Memória compartilhada", card.SharedMemory), ("Resolução", card.Resolution)
            ]));
        }
        foreach (var gpu in live.Where(gpu => !seen.Contains(gpu)))
            sections.Add(new(gpu.Name, GpuMetrics(gpu, Array.IndexOf(live, gpu)), []));
        if (live.Length == 0)
            sections.Add(new("Sensores gráficos disponíveis", [Metric("gpu_temperature", "Temperatura"), Metric("gpu_fan", "Ventoinha")], []));
        return sections.ToArray();
    }

    private TaskbarMetric[] GpuMetrics(GameGpuSensors? gpu, int index)
    {
        if (gpu == null) return [];
        string key = gpu.Name + "." + index;
        return
        [
            Sample(key + ".load", "Uso da GPU", "%", gpu.Load, 100), Sample(key + ".temp", "Temperatura", "°C", gpu.Temperature),
            Sample(key + ".hotspot", "Hot spot", "°C", gpu.HotSpot), Sample(key + ".clock", "Clock do núcleo", "MHz", gpu.CoreClockMHz),
            Sample(key + ".memory", "Clock da memória", "MHz", gpu.MemoryClockMHz), Sample(key + ".power", "Consumo", "W", gpu.PowerWatts),
            Sample(key + ".powerlimit", "Limite de potência", "%", gpu.PowerPercent, 100), Sample(key + ".voltage", "Tensão", "V", gpu.Voltage),
            .. GpuFans(gpu, index)
        ];
    }

    private TaskbarHardwareSection[] Fans(MainboardTabInfo? board, GameGpuSensors[] live)
    {
        var boardSensors = LiveHardwareSensors.GetBoardFanSensors();
        var boardMetrics = boardSensors.Select(sensor => Metric(sensor.Id, sensor.Name, "RPM"))
            .OrderByDescending(fan => fan.Value > 0).ToList();
        if (boardSensors.Length == 0)
        {
            foreach (var fan in new[] { Metric("cpu_fan", "Ventoinha CPU"), Metric("mobo_fan_sys", "Ventoinhas do sistema") })
                if (fan.Value.HasValue) boardMetrics.Add(fan);
        }
        var sections = new List<TaskbarHardwareSection>();
        if (boardMetrics.Count > 0 || board != null)
        {
            sections.Add(new("Ventoinhas da placa-mãe", boardMetrics.ToArray(),
            [
                ("Placa-mãe", board == null ? "" : Join(board.Manufacturer, board.Model)),
                ("BIOS", board?.BiosVersion ?? ""),
                ("Em rotação", boardMetrics.Count(fan => fan.Value > 0).ToString(CultureInfo.CurrentCulture)),
                ("Sensores registrados", boardMetrics.Count.ToString(CultureInfo.CurrentCulture))
            ]));
        }
        foreach (var gpu in live.Where(gpu => gpu.Fans.Length > 0))
            sections.Add(new(gpu.Name, GpuFans(gpu, Array.IndexOf(live, gpu)),
            [
                ("Sensores de ventoinha", gpu.Fans.Length.ToString(CultureInfo.CurrentCulture)),
                ("Em rotação", gpu.Fans.Count(fan => fan.Rpm is > 0).ToString(CultureInfo.CurrentCulture))
            ]));
        if (live.All(gpu => gpu.Fans.Length == 0) && Metric("gpu_fan", "Ventoinha GPU") is { Value: not null } fallback)
            sections.Add(new("Ventoinha da GPU", [fallback], []));
        if (sections.All(section => section.Metrics.Length == 0))
            sections.Insert(0, new("Nenhum sensor de rotação disponível", [], []));
        return sections.ToArray();
    }

    private TaskbarMetric[] GpuFans(GameGpuSensors gpu, int adapter) => gpu.Fans.SelectMany((fan, index) =>
    {
        string key = gpu.Name + "." + adapter + ".fan" + index;
        string name = $"Fan GPU #{index + 1}";
        return new[]
        {
            Sample(key + ".rpm", name, "RPM", fan.Rpm),
            Sample(key + ".percent", name + " · controle", "%", fan.Percent, 100)
        }.Where(metric => metric.Value.HasValue);
    }).ToArray();

    private TaskbarMetric ReadOrSample(string id, string name, string unit, double? value)
    {
        var existing = Metric(id, name, unit);
        return existing.Value.HasValue ? existing : Sample(id + ".live", name, unit, value);
    }

    private TaskbarMetric Metric(string id, string? label = null, string? unit = null)
    {
        var definition = _definitions.GetValueOrDefault(id);
        bool sampled = _hardware.TryGetCurrentValue(id, out float raw) && float.IsFinite(raw);
        double? value = sampled ? raw : LiveHardwareSensors.Handles(id)
            ? LiveHardwareSensors.GetValue(id) : null;
        string name = label ?? definition?.Name ?? id;
        string metricUnit = unit ?? definition?.Unit ?? "";
        int scale = metricUnit == "%" ? 100 : 0;
        return sampled ? new(name, metricUnit, value, _hardware.GetHistory(id, 90), scale)
            : Sample(id, name, metricUnit, value, scale);
    }

    private TaskbarMetric Sample(string key, string name, string unit, double? value, float scale = 0)
    {
        if (value is not double reading || !double.IsFinite(reading)) return new(name, unit, null, [], scale);
        if (!_liveHistory.TryGetValue(key, out var history)) _liveHistory[key] = history = new Queue<float>();
        if (history.Count == 90) history.Dequeue();
        history.Enqueue((float)reading);
        return new(name, unit, reading, history.ToArray(), scale);
    }

    private static string Join(string a, string b) => string.Join(" · ", new[] { a, b }.Where(text => !string.IsNullOrWhiteSpace(text)));
}
