using System.ComponentModel;
using System.Diagnostics;
using Master.Services.Hardware;

namespace Master.Services;

internal sealed record GameCaptureSnapshot(GameWindowState Window, GameFrameStats Frames,
    GameHardwareSample? Hardware, GameSessionFps SessionFps, long FrameQpc);

internal sealed class GameCaptureSession : IDisposable
{
    private readonly Process _targetProcess;
    private readonly PresentMonGameCapture _capture;
    private readonly GameWindowTracker _window;
    private readonly GameWindowsEvents _windowsEvents;
    private readonly CancellationTokenSource _cts = new();
    private readonly Task _samples;
    private readonly Task _hardwareTask;
    private readonly long _monitoringStarted;
    private readonly GameSessionFpsAccumulator _sessionFps = new();
    private readonly object _statsGate = new();
    private long _statsThrough;
    private long _reportThrough;
    private string? _lastRuntime;
    private GameHardwareSample? _latestHardware;
    private readonly GameDiagnosticAccumulator _diagnostic = new();
    private volatile bool _readWireView;
    private GameReportWriter? _report;
    private GameCaptureSnapshot? _snapshot;
    private Task<string>? _finalizing;
    private long _rejectedAtReportStart;
    private bool _disposed;
    private IReadOnlyList<GraphicsAdapter>? _adapters;

    public GameTarget Target { get; }
    public GameCaptureSnapshot? Snapshot => Volatile.Read(ref _snapshot);
    public bool Recording => Volatile.Read(ref _report) != null;
    public bool SourceReady => _capture.HasHeader;
    public bool SourceExited => _capture.HasExited;
    public bool TargetExited => _targetProcess.HasExited;
    public Exception? ReportFailure => Volatile.Read(ref _report)?.Failure;
    public string? SourceError => _capture.ReadFailure();
    public Rectangle? ForegroundBounds => _window.ForegroundBounds();
    public IntPtr GameWindowHandle => _window.WindowHandle;
    public GameSessionFps SessionFps { get { lock (_statsGate) return _sessionFps.Snapshot(); } }
    public bool ReadWireView { get => _readWireView; set => _readWireView = value; }
    public IReadOnlyList<GraphicsAdapter>? Adapters => Volatile.Read(ref _adapters);

    public GameCaptureSession(GameTarget target, PresentMonGameCapture? prearmed = null, long armedSince = 0)
    {
        Target = target;
        _monitoringStarted = prearmed == null ? Stopwatch.GetTimestamp() :
            Stopwatch.GetTimestamp() - (long)Math.Clamp((DateTime.UtcNow - target.StartTimeUtc).TotalSeconds * Stopwatch.Frequency,
                0, Math.Max(0, Stopwatch.GetTimestamp() - armedSince));
        _statsThrough = _monitoringStarted;
        _targetProcess = target.Open();
        try
        {
            _capture = prearmed ?? new PresentMonGameCapture(target.ProcessId);
            try
            {
                _window = new GameWindowTracker(_targetProcess, (qpc, kind, state) => Volatile.Read(ref _report)?.Add(qpc, kind, state));
                try
                {
                    _windowsEvents = new GameWindowsEvents(
                        entry => Volatile.Read(ref _report)?.AddWindowsEvent(entry),
                        (kind, detail) => Volatile.Read(ref _report)?.Add(Stopwatch.GetTimestamp(), kind, new { detail }));
                }
                catch { _window.Dispose(); throw; }
            }
            catch { _capture.Dispose(); throw; }
        }
        catch { _targetProcess.Dispose(); _cts.Dispose(); throw; }
        _capture.Bind(target.ProcessId, frame => Volatile.Read(ref _report)?.Add(frame.Qpc, "frame", frame.Frame),
            () => Recording);
        _samples = Task.Run(() => SampleAsync(_cts.Token));
        _hardwareTask = Task.Run(() => SampleHardwareAsync(_cts.Token));
    }

    public void RefreshWindow() => _window.Refresh();

    public void MarkHudEditing(bool active) => Volatile.Read(ref _report)?.Add(
        Stopwatch.GetTimestamp(), "hudEditing", new { active });

    public void StartReport(string path, GameAnalysisRequirements requirements, bool includeStartup = false)
    {
        var report = new GameReportWriter(path, Target, new
        {
            frameSource = PresentMonGameCapture.Version,
            frameSelection = "fixed process ID and start time; all observed swap chains in raw frames",
            focusHook = _window.FocusEventsAvailable,
            minimizeHook = _window.MinimizeEventsAvailable,
            windowPollIntervalMs = 200,
            sampleTargetIntervalMs = 1000,
            liveDisplayRefreshMs = 500,
            liveFreshnessAfterDeliveryMs = 3000,
            intervalBufferMs = 3000,
            etwBufferLossCountAvailable = false,
            processGpuCounters = "Windows GPU Engine, GPU Process Memory and GPU Adapter Memory by DXGI LUID",
            windowsLogs = _windowsEvents.Coverage,
            notificationCoverage = "WinEvent system alerts and accessible PushNotification-Platform channels. These signals do not confirm that a toast was visible or enumerate all notifications.",
            graphicsAdapters = Volatile.Read(ref _adapters),
            prearmedRecording = includeStartup
        }, requirements, () => Adapters, includeStartup ? _monitoringStarted : null);
        var context = _window.Context(report.StartQpc, report.StartQpc).State;
        report.Add(report.StartQpc, "gameWindowState", new GameWindowEvent("recordingStarted", context));
        lock (_statsGate)
        {
            _reportThrough = report.StartQpc;
            _finalizing = null;
            _rejectedAtReportStart = _capture.RejectedRows;
            if (includeStartup)
                _capture.ReplayAndSubscribe(report.StartQpc, frame => report.Add(frame.Qpc, "frame", frame.Frame),
                    () => Volatile.Write(ref _report, report));
            else Volatile.Write(ref _report, report);
        }
    }

    public Task<string> StopReportAsync(string reason)
    {
        if (_finalizing != null) return _finalizing;
        var report = Volatile.Read(ref _report) ?? throw new InvalidOperationException("Nenhuma gravação em andamento.");
        long end = Stopwatch.GetTimestamp();
        report.CutOff(end);
        return _finalizing = FinalizeAsync(report, end, reason, waitForBufferedFrames: !SourceExited);
    }

    private async Task<string> FinalizeAsync(GameReportWriter report, long end, string reason, bool waitForBufferedFrames)
    {
        try
        {
            if (waitForBufferedFrames) await Task.Delay(3200).ConfigureAwait(false);
            lock (_statsGate)
            {
                CollectReportIntervals(report, end, includePartial: true);
                Interlocked.CompareExchange(ref _report, null, report);
            }
            await report.CompleteAsync(end, reason, _capture.RejectedRows - _rejectedAtReportStart).ConfigureAwait(false);
            return report.Path;
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        {
            throw new System.IO.IOException($"Não foi possível salvar o relatório. Arquivo parcial: {report.PartialPath}", ex);
        }
    }

    private async Task SampleAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(500));
        try
        {
            while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
            {
                long now = Stopwatch.GetTimestamp();
                var window = _window.Context(now, now).State;
                var (frameQpc, _, frames) = _capture.Live(now);
                _lastRuntime = frames.Runtime ?? _lastRuntime;
                frames = frames with { Runtime = _lastRuntime };
                var readings = Volatile.Read(ref _latestHardware);
                lock (_statsGate)
                {
                    if (token.IsCancellationRequested) return;
                    long settled = Math.Min(now - 3 * Stopwatch.Frequency, Math.Max(frameQpc, now - 7 * Stopwatch.Frequency));
                    var stats = CollectSessionFps(settled);
                    Volatile.Write(ref _snapshot, new GameCaptureSnapshot(window, frames, readings, stats, frameQpc));
                    if (Volatile.Read(ref _report) is { } report) CollectReportIntervals(report, settled);
                }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }

    private async Task SampleHardwareAsync(CancellationToken token)
    {
        Process? process = null;
        try
        {
            Volatile.Write(ref _adapters, NativeHardware.ReadGraphics());
            process = Target.Open();
            using (process)
            using (var hardware = new GameHardwareSampler(process))
            using (var wireView = new WireViewSensors())
            using (var timer = new PeriodicTimer(TimeSpan.FromSeconds(1)))
            {
                do
                {
                    if (token.IsCancellationRequested) return;
                    try
                    {
                        var readings = hardware.Read() with
                        {
                            Components = LiveHardwareSensors.GetGameSensors(),
                            WireView = ReadWireView ? wireView.Read() : null
                        };
                        if (!ReadWireView) wireView.Disconnect();
                        Volatile.Write(ref _latestHardware, readings);
                        long now = Stopwatch.GetTimestamp();
                        Volatile.Read(ref _report)?.Add(now, "hardware", readings);
                        lock (_statsGate) _diagnostic.AddHardware(readings);
                    }
                    catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or UnauthorizedAccessException)
                    {
                        Volatile.Read(ref _report)?.Add(Stopwatch.GetTimestamp(), "hardwareSamplingError", new { error = ex.Message });
                    }
                }
                while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false));
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex) when (ex is Win32Exception or ArgumentException or InvalidOperationException or UnauthorizedAccessException)
        {
            Volatile.Read(ref _report)?.Add(Stopwatch.GetTimestamp(), "hardwareSamplingError", new { error = ex.Message });
        }
    }

    private void CollectReportIntervals(GameReportWriter report, long end, bool includePartial = false)
    {
        end = Math.Min(end, report.EndQpc);
        while (_reportThrough < end && (includePartial || _reportThrough + Stopwatch.Frequency <= end))
        {
            long begin = _reportThrough, next = Math.Min(end, begin + Stopwatch.Frequency);
            var context = _window.Context(begin, next);
            var selected = _capture.DominantFrames(begin, next);
            report.AddInterval(next, new GameInterval(report.ElapsedMs(begin), report.ElapsedMs(next), context.State,
                context.Changed, PresentMonGameCapture.Summarize(selected), null, _sessionFps.Snapshot()), selected);
            _reportThrough = next;
        }
    }

    private GameSessionFps CollectSessionFps(long end, bool includePartial = false)
    {
        lock (_statsGate)
        {
            while (_statsThrough < end && (includePartial || _statsThrough + Stopwatch.Frequency <= end))
            {
                long next = Math.Min(end, _statsThrough + Stopwatch.Frequency);
                var frames = _capture.DominantFrames(_statsThrough, next);
                _sessionFps.AddWindow(frames,
                    (from, to) => from < _monitoringStarted || _window.Context(from, to).Changed);
                _diagnostic.AddInterval(PresentMonGameCapture.Summarize(frames), _window.Context(_statsThrough, next).State.State);
                _statsThrough = next;
            }
            return _sessionFps.Snapshot();
        }
    }

    public GameCaptureDiagnosis Diagnose(GameAnalysisRequirements requirements)
    {
        lock (_statsGate)
            return _diagnostic.Evaluate(_sessionFps.Snapshot(), Adapters, requirements);
    }

    public string? Shutdown(string reason)
    {
        if (_disposed) return null;
        _disposed = true;
        var report = Volatile.Read(ref _report);
        var saving = _finalizing;
        long end = Stopwatch.GetTimestamp();
        if (saving == null) report?.CutOff(end);
        _cts.Cancel();
        _window.Dispose();
        _windowsEvents.Dispose();
        _capture.Dispose();
        CollectSessionFps(end, includePartial: true);
        _targetProcess.Dispose();
        _ = Task.WhenAll(_samples, _hardwareTask).ContinueWith(_ => _cts.Dispose(), TaskScheduler.Default);
        if (saving is { IsCompleted: false }) return saving.GetAwaiter().GetResult();
        if (saving != null) return null;
        return report == null ? null : FinalizeAsync(report, end, reason, waitForBufferedFrames: false).GetAwaiter().GetResult();
    }

    public void Dispose() => Shutdown("monitoringStopped");
}
