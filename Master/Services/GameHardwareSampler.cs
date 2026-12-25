using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Master.Services.Hardware;

namespace Master.Services;

internal sealed class GameHardwareSampler(Process process) : IDisposable
{
    private sealed record Counter(PerformanceCounter Reader, string Luid, string Metric);
    private sealed record EngineActivity(int ProcessId, string Luid, string Engine, string Type, double Load);
    private readonly int _pid = process.Id;
    private readonly Dictionary<(string Category, string Instance, string Metric), Counter> _counters = new();
    private Dictionary<string, CounterSample> _previousGpuEngineSamples = new(StringComparer.OrdinalIgnoreCase);
    private long _nextDiscovery;
    private (ulong Idle, ulong Total)? _lastSystemCpu;
    private (long Qpc, TimeSpan Total)? _lastGameCpu;

    public GameHardwareSample Read()
    {
        long now = Stopwatch.GetTimestamp();
        if (now >= _nextDiscovery)
        {
            RefreshCounters();
            _nextDiscovery = now + 5 * Stopwatch.Frequency;
        }

        double? gameCpu = null;
        long? workingSet = null;
        try
        {
            process.Refresh();
            var total = process.TotalProcessorTime;
            if (_lastGameCpu is { } last && now > last.Qpc)
                gameCpu = Math.Clamp(100 * (total - last.Total).TotalSeconds / Stopwatch.GetElapsedTime(last.Qpc, now).TotalSeconds / Environment.ProcessorCount, 0, 100);
            _lastGameCpu = (now, total);
            workingSet = process.WorkingSet64;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException) { }

        var engines = ReadGpuEngines().ToLookup(engine => engine.Luid);
        var memoryCounters = _counters.Values.ToLookup(counter => counter.Luid);
        var graphics = memoryCounters.Select(group => group.Key).Union(engines.Select(group => group.Key)).Select(luid =>
        {
            var values = memoryCounters[luid].Select(counter => (counter.Metric, Value: ReadCounter(counter))).ToArray();
            long? Sum(string metric)
            {
                var present = values.Where(value => value.Metric == metric).Select(value => value.Value).OfType<long>().ToArray();
                return present.Length > 0 ? present.Sum() : null;
            }
            var processEngines = engines[luid].Where(engine => engine.ProcessId == _pid);
            var adapter3d = engines[luid].Where(engine => engine.Type == "3d").GroupBy(engine => engine.Engine).ToArray();
            return new GameGpuSample(luid,
                processEngines.Where(engine => engine.Type == "3d").Select(engine => (double?)engine.Load).Max(),
                processEngines.Where(engine => engine.Type == "compute").Select(engine => (double?)engine.Load).Max(),
                Sum("processDedicated"), Sum("processShared"), Sum("adapterDedicated"),
                adapter3d.Select(group => (double?)Math.Min(100, group.Sum(engine => engine.Load))).Max(),
                adapter3d.Select(group => (double?)Math.Min(100, group.Where(engine => engine.ProcessId != _pid).Sum(engine => engine.Load))).Max());
        }).ToArray();
        var memory = NativeHardware.ReadMemory();
        return new(ReadSystemCpu(), gameCpu, workingSet, memory.Total > 0 ? memory.Total : null,
            memory.Total > 0 ? memory.Available : null, graphics);
    }

    private void RefreshCounters()
    {
        var next = new HashSet<(string Category, string Instance, string Metric)>();
        string pidPrefix = $"pid_{_pid}_";
        foreach (var category in new[] { "GPU Process Memory", "GPU Adapter Memory" })
        {
            string[] instances;
            try { instances = new PerformanceCounterCategory(category).GetInstanceNames(); }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or UnauthorizedAccessException) { continue; }

            foreach (string instance in instances)
            {
                bool adapter = category == "GPU Adapter Memory";
                if (!adapter && !instance.StartsWith(pidPrefix, StringComparison.OrdinalIgnoreCase)) continue;
                if (ParseLuid(instance) is not string luid) continue;
                Add(category, instance, "Dedicated Usage", luid, adapter ? "adapterDedicated" : "processDedicated");
                if (!adapter) Add(category, instance, "Shared Usage", luid, "processShared");
            }
        }
        foreach (var key in _counters.Keys.Where(key => !next.Contains(key)).ToArray())
        {
            _counters[key].Reader.Dispose();
            _counters.Remove(key);
        }

        void Add(string category, string instance, string name, string luid, string metric)
        {
            var key = (category, instance, metric);
            next.Add(key);
            if (_counters.ContainsKey(key)) return;
            PerformanceCounter? reader = null;
            try
            {
                reader = new PerformanceCounter(category, name, instance, true);
                _counters.Add(key, new Counter(reader, luid, metric));
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or UnauthorizedAccessException) { reader?.Dispose(); }
        }
    }

    private List<EngineActivity> ReadGpuEngines()
    {
        var result = new List<EngineActivity>();
        try
        {
            var category = new PerformanceCounterCategory("GPU Engine");
            var utilization = category.ReadCategory()["Utilization Percentage"];
            if (utilization == null) return result;
            var next = new Dictionary<string, CounterSample>(StringComparer.OrdinalIgnoreCase);
            foreach (InstanceData instance in utilization.Values)
            {
                string name = instance.InstanceName;
                string? type = name.Contains("_engtype_3D", StringComparison.OrdinalIgnoreCase) ? "3d" :
                    name.Contains("_engtype_Compute", StringComparison.OrdinalIgnoreCase) ? "compute" : null;
                int pidEnd = name.Length > 4 ? name.IndexOf('_', 4) : -1;
                if (type == null || !name.StartsWith("pid_", StringComparison.OrdinalIgnoreCase) || pidEnd < 5 ||
                    !int.TryParse(name.AsSpan(4, pidEnd - 4), out int pid) || ParseLuid(name) is not string luid) continue;
                next[name] = instance.Sample;
                if (!_previousGpuEngineSamples.TryGetValue(name, out var previous) || previous.RawValue > instance.Sample.RawValue ||
                    previous.TimeStamp100nSec >= instance.Sample.TimeStamp100nSec) continue;
                double load = CounterSample.Calculate(previous, instance.Sample);
                if (double.IsFinite(load) && load >= 0)
                    result.Add(new EngineActivity(pid, luid, name[(pidEnd + 1)..], type, Math.Min(100, load)));
            }
            _previousGpuEngineSamples = next;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or UnauthorizedAccessException) { _previousGpuEngineSamples.Clear(); }
        return result;
    }

    internal static string? ParseLuid(string instance)
    {
        int start = instance.IndexOf("luid_0x", StringComparison.OrdinalIgnoreCase);
        if (start < 0 || start + 26 > instance.Length) return null;
        string high = instance.Substring(start + 7, 8);
        string low = instance.Substring(start + 18, 8);
        return high.All(Uri.IsHexDigit) && low.All(Uri.IsHexDigit) ? $"{high.ToUpperInvariant()}:{low.ToUpperInvariant()}" : null;
    }

    private static long? ReadCounter(Counter counter)
    {
        try
        {
            long value = counter.Reader.RawValue;
            return value >= 0 ? value : null;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or UnauthorizedAccessException) { return null; }
    }

    private double? ReadSystemCpu()
    {
        if (!GetSystemTimes(out ulong idle, out ulong kernel, out ulong user)) return null;
        ulong total = kernel + user;
        var last = _lastSystemCpu;
        _lastSystemCpu = (idle, total);
        if (last is not { } baseline || baseline.Total >= total || baseline.Idle > idle) return null;
        return Math.Clamp(100 * (1 - (idle - baseline.Idle) / (double)(total - baseline.Total)), 0, 100);
    }

    public void Dispose()
    {
        foreach (var counter in _counters.Values) counter.Reader.Dispose();
        _counters.Clear();
    }

    [DllImport("kernel32.dll")] private static extern bool GetSystemTimes(out ulong idle, out ulong kernel, out ulong user);
}
