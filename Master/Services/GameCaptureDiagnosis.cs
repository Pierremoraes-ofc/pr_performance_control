using Master.Services.Hardware;

namespace Master.Services;

public sealed record GameAnalysisRequirements(int TargetFps = 60, decimal RecommendedVramGiB = 0, decimal RecommendedRamGiB = 0);

internal sealed record GameCaptureDiagnosis(string Grade, GameAnalysisRequirements Reference, long MeasuredFrames,
    int IntervalsWithFrames, int ForegroundIntervalsWithoutFrames, int OtherIntervalsWithoutFrames, int HardwareSamples,
    double? AverageFps, double? Low1Fps, double? MeanGpuBusyMs, double? MeanCpuBusyMs, double? MeanGameGpu3dPercent,
    double? PeakGameVramGiB, double? PeakAdapterVramGiB, double? DedicatedVramGiB, double? RamGiB, double? PeakRamUsedGiB,
    string? GraphicsAdapter, double? PeakGpuWatts, double? PeakGpuTemperatureC, double? PeakCpuWatts, string[] Findings);

internal sealed class GameDiagnosticAccumulator
{
    private const double GiB = 1024d * 1024 * 1024;
    private int _active, _noFramesFocused, _noFramesOther, _hardwareSamples;
    private long _gpuMeasures, _cpuMeasures, _engineMeasures;
    private double _gpuMs, _cpuMs, _enginePercent;
    private double? _ram, _peakRam;
    private double? _peakCpuWatts;
    private readonly Dictionary<string, (long? Process, long? Adapter)> _vram = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<(uint Vendor, uint? Device, string Name), (double? Watts, double? Temperature)> _sensorPeaks = new();

    public void AddInterval(GameFrameStats stats, string window)
    {
        if (stats.FrameRecords > 0) _active++;
        else if (window == "foreground") _noFramesFocused++;
        else _noFramesOther++;
        int count = Math.Max(1, stats.ApplicationPresentIntervals);
        if (stats.MeanGpuBusyMs is double gpu) { _gpuMs += gpu * count; _gpuMeasures += count; }
        if (stats.MeanCpuBusyMs is double cpu) { _cpuMs += cpu * count; _cpuMeasures += count; }
    }

    public void AddHardware(GameHardwareSample sample)
    {
        _hardwareSamples++;
        if (sample.Graphics.Select(gpu => gpu.Process3dEnginePercent).OfType<double>().DefaultIfEmpty(-1).Max() is >= 0 and var usage)
        { _enginePercent += usage; _engineMeasures++; }
        foreach (var gpu in sample.Graphics)
        {
            var previous = _vram.GetValueOrDefault(gpu.AdapterLuid);
            _vram[gpu.AdapterLuid] = (Peak(previous.Process, gpu.ProcessDedicatedBytes), Peak(previous.Adapter, gpu.AdapterDedicatedBytes));
        }
        if (sample.Components is { } components)
        {
            _peakCpuWatts = SensorPeak(_peakCpuWatts, components.Cpu?.PowerWatts);
            foreach (var gpu in components.Graphics)
            {
                var key = (gpu.VendorId, gpu.DeviceId, gpu.Name);
                var previous = _sensorPeaks.GetValueOrDefault(key);
                _sensorPeaks[key] = (SensorPeak(previous.Watts, gpu.PowerWatts), SensorPeak(previous.Temperature, gpu.Temperature));
            }
        }
        if (sample.SystemMemoryTotalBytes is ulong total)
        {
            _ram = total / GiB;
            if (sample.SystemMemoryAvailableBytes is ulong available && available <= total)
                _peakRam = Math.Max(_peakRam ?? 0, (total - available) / GiB);
        }

        static long? Peak(long? old, long? reading) => reading.HasValue ? Math.Max(old ?? reading.Value, reading.Value) : old;
        static double? SensorPeak(double? old, double? reading) => reading.HasValue ? Math.Max(old ?? reading.Value, reading.Value) : old;
    }

    public GameCaptureDiagnosis Evaluate(GameSessionFps fps, IReadOnlyList<GraphicsAdapter>? adapters, GameAnalysisRequirements reference)
    {
        int target = Math.Clamp(reference.TargetFps, 1, 1000);
        string grade = fps is { Frames: >= 100, Average: double average, Low1: double low } && fps.ObservedFrameTimeMs >= 3000
            ? average >= target * 1.1 && low >= target * .9 ? "Ótimo"
            : average >= target && low >= target * .75 ? "Bom"
            : average >= target * .75 && low >= target * .5 ? "Regular" : "Ruim"
            : "Dados insuficientes";
        var findings = new List<string>();
        if (grade == "Dados insuficientes") findings.Add("A classificação precisa de 100 quadros e pelo menos três segundos de frametime observado.");
        else findings.Add($"Classificação frente à meta de {target} FPS, usando a média e o 1% low.");
        double? gpuBusy = _gpuMeasures == 0 ? null : _gpuMs / _gpuMeasures;
        double? cpuBusy = _cpuMeasures == 0 ? null : _cpuMs / _cpuMeasures;
        double budget = 1000d / target;
        if (gpuBusy >= budget * .9 && gpuBusy > (cpuBusy ?? 0))
            findings.Add("O tempo ocupado da GPU está próximo ou acima do orçamento por quadro da meta.");
        else if (cpuBusy >= budget * .9 && cpuBusy > (gpuBusy ?? 0))
            findings.Add("O tempo ocupado da CPU está próximo ou acima do orçamento por quadro da meta.");
        var gpu = (adapters ?? []).Where(adapter => _vram.GetValueOrDefault(adapter.Luid).Process > 0)
            .OrderByDescending(adapter => _vram[adapter.Luid].Process).FirstOrDefault() ?? (adapters?.Count == 1 ? adapters[0] : null);
        var memory = gpu == null ? default : _vram.GetValueOrDefault(gpu.Luid);
        var matchedSensors = gpu == null ? default : _sensorPeaks.FirstOrDefault(reading => reading.Key.Vendor == gpu.VendorId &&
            (reading.Key.Device == gpu.DeviceId || reading.Key.Name.Equals(gpu.Name, StringComparison.OrdinalIgnoreCase))).Value;
        double? dedicated = gpu?.DedicatedVideo is > 0 ? gpu.DedicatedVideo / GiB : null;
        double? adapterPeak = memory.Adapter / GiB;
        if (dedicated.HasValue && adapterPeak >= dedicated * .9) findings.Add("O pico de VRAM dedicada do adaptador atingiu pelo menos 90% da capacidade.");
        if (_ram.HasValue && _peakRam >= _ram * .9) findings.Add("O pico de uso de RAM do sistema atingiu pelo menos 90% da capacidade.");
        Compare((double)reference.RecommendedVramGiB, dedicated, "VRAM dedicada");
        Compare((double)reference.RecommendedRamGiB, _ram, "RAM");
        if (_noFramesFocused > 0) findings.Add($"Houve {_noFramesFocused} intervalo(s) em primeiro plano sem quadros observados.");
        return new(grade, reference, fps.Frames, _active, _noFramesFocused, _noFramesOther, _hardwareSamples,
            fps.Average, fps.Low1, gpuBusy, cpuBusy, _engineMeasures == 0 ? null : _enginePercent / _engineMeasures,
            memory.Process / GiB, adapterPeak, dedicated, _ram, _peakRam, gpu?.Name, matchedSensors.Watts,
            matchedSensors.Temperature, _peakCpuWatts, findings.ToArray());

        void Compare(double recommended, double? measured, string label)
        {
            if (recommended <= 0) return;
            findings.Add(measured == null ? $"Capacidade de {label} indisponível para comparar com {recommended:0.#} GiB."
                : $"{label}: {measured:0.#} GiB { (measured < recommended ? "abaixo de" : "atende a") } {recommended:0.#} GiB recomendados.");
        }
    }
}
