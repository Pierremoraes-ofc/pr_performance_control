using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading.Channels;
using Master.Services.Hardware;

namespace Master.Services;

internal sealed class GameReportWriter
{
    private sealed record Entry(long Qpc, string Kind, object Data);
    private sealed record Completion(long EndQpc, string Reason, long RejectedCsvRows);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly Channel<Entry> _entries = Channel.CreateBounded<Entry>(new BoundedChannelOptions(32_768)
    {
        SingleReader = true,
        FullMode = BoundedChannelFullMode.Wait
    });
    private readonly ConcurrentDictionary<string, int> _dropped = new();
    private readonly long _startQpc;
    private readonly DateTimeOffset _startedUtc;
    private readonly Task _writeTask;
    private readonly bool _allowOverwrite;
    private readonly GameAnalysisRequirements _reference;
    private readonly Func<IReadOnlyList<GraphicsAdapter>?> _adapters;
    private readonly GameSessionFpsAccumulator _recordedFps = new();
    private long _endQpc = long.MaxValue;
    private Completion? _completion;

    public string Path { get; }
    public string PartialPath { get; }
    public Exception? Failure => _writeTask.Exception?.GetBaseException();
    public long StartQpc => _startQpc;
    public long EndQpc => Volatile.Read(ref _endQpc);
    public double ElapsedMs(long qpc) => (qpc - _startQpc) * (1000.0 / Stopwatch.Frequency);

    public GameReportWriter(string path, GameTarget target, object coverage, GameAnalysisRequirements reference,
        Func<IReadOnlyList<GraphicsAdapter>?> adapters, long? startQpc)
    {
        Path = path;
        _reference = reference;
        _adapters = adapters;
        long now = Stopwatch.GetTimestamp();
        _startQpc = startQpc.HasValue ? Math.Min(now, startQpc.Value) : now;
        _startedUtc = DateTimeOffset.UtcNow - Stopwatch.GetElapsedTime(_startQpc, now);
        _allowOverwrite = File.Exists(path);
        PartialPath = path + $".{Guid.NewGuid():N}.partial";
        var stream = new FileStream(PartialPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read, 64 * 1024);
        var hardware = SystemInfoService.CachedSnapshot;
        var metadata = new
        {
            schemaVersion = 2,
            reportType = "prPerformance.gameCapture",
            startedUtc = _startedUtc,
            clock = new { recordingStartQpc = _startQpc, frequencyHz = Stopwatch.Frequency,
                timelineOrder = "delivery order; sort by elapsedMs then sequence for chronological analysis",
                windowsEventClock = "event UTC projected onto the recording QPC clock" },
            target,
            system = new { windowsVersion = Environment.OSVersion.Version.ToString(),
                logicalProcessors = Environment.ProcessorCount, cpu = hardware?.Cpu.ProcessorName,
                videoDrivers = hardware?.GraphicsCards.Select(adapter => new { adapter.Name, adapter.DriverVersion, adapter.DriverDate }).ToArray() },
            coverage, analysisReference = reference,
            measurementNotes = new[]
            {
                "Frame records include the original PresentMon fields. Calculations use the swap chain with application intervals and greatest display activity in each window.",
                "Focus, minimize, display and Windows events mark observed context. Timing overlap alone does not establish a cause.",
                "No observed frames, unavailable counters and measures without valid intervals are represented by null FPS or null telemetry values.",
                "Frame intervals can span a focus transition. Window events are preserved at their own timestamps; interval samples are provisional when ETW delivery is delayed.",
                "Monitoring session FPS excludes frames spanning game-window state transitions. Recording FPS is scoped to this file and includes window-state transitions. Minimum and maximum are extrema of sampled windows. Low values use the mean duration of the slowest frames. Quantiles use a 0.5% logarithmic frametime histogram.",
                "Hardware samples use their own timestamps. Frame and hardware events can arrive independently.",
                "GPU engine percentages are sampled from Windows counters. Game, adapter and other-process activity represent the busiest matching engine for each measure. Dedicated bytes can be system memory on integrated adapters."
            }
        };
        _writeTask = Task.Run(() => WriteAsync(stream, metadata));
    }

    public void AddInterval(long qpc, GameInterval interval, GameFrameEvent[] selected)
    {
        _recordedFps.AddWindow(selected, (from, _) => from < _startQpc);
        Add(qpc, "interval", interval);
    }

    public void Add(long qpc, string kind, object data)
    {
        if (qpc < _startQpc || qpc > Volatile.Read(ref _endQpc)) return;
        if (!_entries.Writer.TryWrite(new Entry(qpc, kind, data))) _dropped.AddOrUpdate(kind, 1, (_, count) => count + 1);
    }

    public void AddWindowsEvent(GameWindowsEvent data)
    {
        long relative = (long)((data.TimestampUtc - _startedUtc).TotalSeconds * Stopwatch.Frequency);
        Add(_startQpc + relative, "windowsEvent", data);
    }

    public void CutOff(long endQpc) => Volatile.Write(ref _endQpc, endQpc);

    public Task CompleteAsync(long endQpc, string reason, long rejectedRows)
    {
        CutOff(endQpc);
        _completion = new Completion(endQpc, reason, rejectedRows);
        _entries.Writer.TryComplete();
        return _writeTask;
    }

    private async Task WriteAsync(FileStream stream, object metadata)
    {
        using (stream)
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            writer.WritePropertyName("metadata");
            JsonSerializer.Serialize(writer, metadata, Json);
            writer.WriteStartArray("timeline");
            long sequence = 0;
            long firstFrameQpc = long.MaxValue, lastFrameQpc = long.MinValue;
            long delayedFrames = 0, estimatedIntervals = 0;
            double maximumDeliveryDelayMs = 0;
            var counts = new Dictionary<string, long>();
            var diagnostic = new GameDiagnosticAccumulator();
            await foreach (var entry in _entries.Reader.ReadAllAsync().ConfigureAwait(false))
            {
                writer.WriteStartObject();
                writer.WriteNumber("sequence", ++sequence);
                writer.WriteNumber("elapsedMs", ElapsedMs(entry.Qpc));
                writer.WriteString("kind", entry.Kind);
                writer.WritePropertyName("data");
                JsonSerializer.Serialize(writer, entry.Data, Json);
                writer.WriteEndObject();
                counts[entry.Kind] = counts.GetValueOrDefault(entry.Kind) + 1;
                if (entry.Kind == "frame")
                {
                    firstFrameQpc = Math.Min(firstFrameQpc, entry.Qpc);
                    lastFrameQpc = Math.Max(lastFrameQpc, entry.Qpc);
                    if (entry.Data is GameFrame frame)
                    {
                        if (frame.DeliveryDelayMs > 3000) delayedFrames++;
                        maximumDeliveryDelayMs = Math.Max(maximumDeliveryDelayMs, frame.DeliveryDelayMs ?? 0);
                        if (frame.PresentIntervalSource == "differenceBetweenApplicationQpc") estimatedIntervals++;
                    }
                }
                else if (entry.Data is GameInterval interval) diagnostic.AddInterval(interval.Frames, interval.Window.State);
                else if (entry.Data is GameHardwareSample hardware) diagnostic.AddHardware(hardware);
                if (writer.BytesPending >= 64 * 1024) writer.Flush();
            }

            var end = _completion!;
            writer.WriteEndArray();
            writer.WritePropertyName("summary");
            JsonSerializer.Serialize(writer, new
            {
                endedUtc = _startedUtc.AddMilliseconds(ElapsedMs(end.EndQpc)),
                durationMs = ElapsedMs(end.EndQpc),
                endReason = end.Reason,
                firstObservedFrameElapsedMs = firstFrameQpc == long.MaxValue ? (double?)null : ElapsedMs(firstFrameQpc),
                lastObservedFrameElapsedMs = lastFrameQpc == long.MinValue ? (double?)null : ElapsedMs(lastFrameQpc),
                counts,
                discardedByReportQueue = _dropped,
                rejectedPresentMonRows = end.RejectedCsvRows,
                delivery = new { framesDeliveredAfterThreeSeconds = delayedFrames, maximumDeliveryDelayMs, estimatedIntervals },
                recordingFps = _recordedFps.Snapshot(),
                diagnosis = diagnostic.Evaluate(_recordedFps.Snapshot(), _adapters(), _reference),
                graphicsAdapters = _adapters()
            }, Json);
            writer.WriteEndObject();
            writer.Flush();
            stream.Flush(flushToDisk: true);
        }
        File.Move(PartialPath, Path, overwrite: _allowOverwrite);
    }
}
