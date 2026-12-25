using System.Globalization;
using Master.Services;
using Master.Services.Hardware;

namespace Master.Controls;

internal sealed record GameHudMetric(string Id, string Section, string Label,
    Func<GameHudValues, string?> Read, Func<GameHudValues, double?[]>? Chart = null);

internal sealed class GameHudValues
{
    public GameFrameStats? Frames { get; }
    public GameSessionFps? Session { get; }
    public GameHardwareSample? Hardware { get; }
    public GameCpuSensors? Cpu => Hardware?.Components?.Cpu;
    public WireViewSnapshot? WireView => Hardware?.WireView;
    public GameGpuSample? Gpu { get; }
    public GameGpuSensors? GpuSensors { get; }
    public double?[] FpsHistory { get; }
    public double?[] FrameHistory { get; }

    public GameHudValues(GameCaptureSnapshot? snapshot, GameSessionFps? session,
        IReadOnlyList<GraphicsAdapter>? adapters, double?[] fpsHistory, double?[] frameHistory)
    {
        Frames = snapshot?.Frames;
        Session = session;
        Hardware = snapshot?.Hardware;
        FpsHistory = fpsHistory;
        FrameHistory = frameHistory;
        var counters = Hardware?.Graphics;
        Gpu = counters?.Where(gpu => gpu.Process3dEnginePercent.HasValue || gpu.ProcessComputeEnginePercent.HasValue || gpu.ProcessDedicatedBytes > 0)
            .OrderByDescending(gpu => Math.Max(gpu.Process3dEnginePercent ?? -1, gpu.ProcessComputeEnginePercent ?? -1))
            .ThenByDescending(gpu => gpu.ProcessDedicatedBytes).FirstOrDefault() ?? (counters?.Length == 1 ? counters[0] : null);

        var sensors = Hardware?.Components?.Graphics;
        if (sensors == null) return;
        var adapter = adapters?.FirstOrDefault(adapter => adapter.Luid == Gpu?.AdapterLuid);
        if (adapter == null)
        {
            if (sensors.Length == 1 && (adapters?.Count ?? 0) <= 1) GpuSensors = sensors[0];
            return;
        }
        var matches = sensors.Where(sensor => sensor.VendorId == adapter.VendorId &&
            (sensor.DeviceId == adapter.DeviceId || sensor.Name.Equals(adapter.Name, StringComparison.OrdinalIgnoreCase))).ToArray();
        if (matches.Length == 1) GpuSensors = matches[0];
    }
}

internal static class GameHudMetrics
{
    internal const string Accessory = "WireView Pro II";
    public static readonly GameHudMetric[] Catalog = Build();

    private static GameHudMetric[] Build()
    {
        var metrics = new List<GameHudMetric>();
        const string frames = "Desempenho", gpu = "GPU", vram = "Memória de vídeo", fans = "Ventoinhas da GPU", cpu = "CPU", ram = "RAM";
        Number("fps", frames, "FPS atual", "FPS", v => v.Frames?.ApplicationFps, 1);
        Number("fpsDisplay", frames, "FPS na tela", "FPS", v => v.Frames?.DisplayFps, 1);
        Number("frameMs", frames, "Frametime", "ms", v => v.Frames?.MeanPresentIntervalMs, 2);
        Number("fpsAverage", frames, "FPS médio", "FPS", v => v.Session?.Average, 1);
        Number("fpsMin", frames, "FPS mínimo", "FPS", v => v.Session?.Minimum, 1);
        Number("fpsMax", frames, "FPS máximo", "FPS", v => v.Session?.Maximum, 1);
        Number("fpsLow1", frames, "1% low", "FPS", v => v.Session?.Low1, 1);
        Number("fpsLow01", frames, "0,1% low", "FPS", v => v.Session?.LowPoint1, 1);
        Number("frameP95", frames, "Frametime P95", "ms", v => v.Frames?.P95PresentIntervalMs, 2);
        Number("frameMax", frames, "Frametime máx.", "ms", v => v.Frames?.MaxPresentIntervalMs, 2);
        Number("dropped", frames, "Não exibidos", "", v => v.Frames?.FramesNotDisplayed);
        metrics.Add(new("runtime", frames, "API gráfica", v => v.Frames?.Runtime));
        metrics.Add(new("fpsChart", frames, "Histórico de FPS", _ => null, v => v.FpsHistory));
        metrics.Add(new("frameChart", frames, "Histórico de frametime", _ => null, v => v.FrameHistory));

        Number("gpuTemp", gpu, "Temperatura", "°C", v => v.GpuSensors?.Temperature);
        Number("gpuHotSpot", gpu, "Hot spot", "°C", v => v.GpuSensors?.HotSpot);
        Number("gpuLoad", gpu, "Uso total", "%", v => v.GpuSensors?.Load ?? v.Gpu?.Adapter3dEnginePercent);
        Number("gpuGame", gpu, "GPU 3D do jogo", "%", v => v.Gpu?.Process3dEnginePercent);
        Number("gpuOther", gpu, "GPU 3D de outros", "%", v => v.Gpu?.OtherProcesses3dEnginePercent);
        Number("gpuCore", gpu, "Clock do núcleo", "MHz", v => v.GpuSensors?.CoreClockMHz);
        Number("gpuWatts", gpu, "Potência", "W", v => v.GpuSensors?.PowerWatts, 1);
        Number("gpuVolts", gpu, "Tensão", "V", v => v.GpuSensors?.Voltage, 3);
        Number("gpuPowerLimit", gpu, "Potência / limite", "%", v => v.GpuSensors?.PowerPercent);
        Number("vramTotalUsed", vram, "VRAM usada", "MiB", v => v.Gpu?.AdapterDedicatedBytes / 1048576.0);
        Number("vramClock", vram, "Clock da VRAM", "MHz", v => v.GpuSensors?.MemoryClockMHz);
        Number("vramGame", vram, "VRAM do jogo", "MiB", v => v.Gpu?.ProcessDedicatedBytes / 1048576.0);
        Number("vramShared", vram, "Compart. do jogo", "MiB", v => v.Gpu?.ProcessSharedBytes / 1048576.0);
        for (int i = 0; i < 3; i++)
        {
            int index = i;
            Number($"fan{i + 1}Rpm", fans, $"Fan {i + 1} · rotação", "RPM", v => v.GpuSensors?.Fans.ElementAtOrDefault(index)?.Rpm);
            Number($"fan{i + 1}Percent", fans, $"Fan {i + 1} · nível", "%", v => v.GpuSensors?.Fans.ElementAtOrDefault(index)?.Percent);
        }

        Number("cpuTemp", cpu, "Temperatura", "°C", v => v.Cpu?.Temperature);
        Number("cpuLoad", cpu, "Uso total", "%", v => v.Hardware?.SystemCpuPercent ?? v.Cpu?.Load);
        Number("cpuGame", cpu, "CPU do jogo", "%", v => v.Hardware?.GameCpuPercentOfSystem, 1);
        Number("cpuClock", cpu, "Clock médio", "MHz", v => v.Cpu?.ClockMHz);
        Number("cpuPower", cpu, "Potência", "W", v => v.Cpu?.PowerWatts, 1);
        Number("ramUsed", ram, "RAM usada", "MiB", v => (v.Hardware?.SystemMemoryTotalBytes - v.Hardware?.SystemMemoryAvailableBytes) / 1048576.0);
        Number("ramGame", ram, "RAM do jogo", "MiB", v => v.Hardware?.GameWorkingSetBytes / 1048576.0);

        metrics.Add(new("wireConnection", Accessory, "Conexão USB", v => v.WireView != null ? "Conectado" : "Aguardando"));
        Number("wireWatts", Accessory, "Potência conector", "W", v => v.WireView?.Watts, 1);
        Number("wireAmps", Accessory, "Corrente total", "A", v => v.WireView?.Amps, 1);
        Number("wireVolts", Accessory, "Tensão média", "V", v => v.WireView?.AverageVolts, 2);
        Number("wireTempIn", Accessory, "Temp. entrada", "°C", v => v.WireView?.InputTemperature, 1);
        Number("wireTempOut", Accessory, "Temp. saída", "°C", v => v.WireView?.OutputTemperature, 1);
        Number("wireProbe1", Accessory, "Sonda externa 1", "°C", v => v.WireView?.Probe1, 1);
        Number("wireProbe2", Accessory, "Sonda externa 2", "°C", v => v.WireView?.Probe2, 1);
        Number("wireRating", Accessory, "Capacidade cabo", "W", v => v.WireView?.CableWatts);
        Number("wireFan", Accessory, "Nível ventilador", "%", v => v.WireView?.FanPercent);
        for (int i = 0; i < 6; i++)
        {
            int index = i;
            Number($"wirePin{i + 1}V", Accessory, $"Pino {i + 1} · tensão", "V", v => v.WireView?.Pins.ElementAtOrDefault(index)?.Volts, 2);
            Number($"wirePin{i + 1}A", Accessory, $"Pino {i + 1} · corrente", "A", v => v.WireView?.Pins.ElementAtOrDefault(index)?.Amps, 2);
            Number($"wirePin{i + 1}W", Accessory, $"Pino {i + 1} · potência", "W", v => v.WireView?.Pins.ElementAtOrDefault(index)?.Watts, 1);
        }
        return metrics.ToArray();

        void Number(string id, string section, string label, string unit, Func<GameHudValues, double?> read, int decimals = 0) =>
            metrics.Add(new(id, section, label, values => read(values) is double value && double.IsFinite(value)
                ? value.ToString(decimals == 0 ? "0" : "0." + new string('0', decimals), CultureInfo.CurrentCulture) + (unit.Length == 0 ? "" : " " + unit)
                : null));
    }
}
