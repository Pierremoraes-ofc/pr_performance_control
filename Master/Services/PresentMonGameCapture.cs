using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;

namespace Master.Services;

internal sealed class PresentMonGameCapture : IDisposable
{
    internal const string Version = "CX-PresentMon 2.6.1";
    private readonly string _binary = Path.Combine(AppContext.BaseDirectory, "Dependencies", "PresentMon", "CX-PresentMon-2.6.1-x64.exe");
    private readonly string _sessionName = $"PR-Performance-{Guid.NewGuid():N}";
    private readonly object _framesGate = new();
    private readonly Queue<GameFrameEvent> _recent = new();
    private readonly Dictionary<(int Pid, string Chain), long> _lastApplicationFrame = new();
    private readonly Process _process;
    private readonly Task _reader;
    private readonly Task<string> _readError;
    private long _rejectedRows;
    private long _latestQpc, _lastDelivery;
    private int _targetPid;
    private Action<GameFrameEvent>? _onFrame;
    private Func<bool>? _includeRaw;
    private volatile bool _captureStartupFields;
    private const int MaxRecent = 65_536;
    private volatile bool _hasHeader;
    private volatile string? _readFailure;

    public bool HasHeader => _hasHeader;
    public bool HasExited => _process.HasExited || _readFailure != null;
    public long RejectedRows => Interlocked.Read(ref _rejectedRows);
    public bool CaptureStartupFields { set => _captureStartupFields = value; }

    private readonly bool _watchFiveM;

    public PresentMonGameCapture(int targetPid, string? executable = null, bool watchFiveM = false)
    {
        _targetPid = targetPid;
        _watchFiveM = watchFiveM;
        var info = CreateStartInfo();
        if (!watchFiveM)
        {
            info.ArgumentList.Add(executable == null ? "--process_id" : "--process_name");
            info.ArgumentList.Add(executable ?? targetPid.ToString(CultureInfo.InvariantCulture));
        }
        foreach (string arg in new[] { "--output_stdout", "--no_console_stats", "--qpc_time", "--no_track_input", "--track_frame_type",
            "--track_app_timing", "--write_display_metadata", "--set_circular_buffer_size", "8192", "--session_name", _sessionName })
            info.ArgumentList.Add(arg);

        _process = Process.Start(info) ?? throw new InvalidOperationException("O PresentMon não iniciou.");
        _readError = _process.StandardError.ReadToEndAsync();
        _reader = Task.Run(ReadFramesAsync);
    }

    public void Bind(int pid, Action<GameFrameEvent> onFrame, Func<bool> includeRaw)
    {
        lock (_framesGate)
        {
            _targetPid = pid;
            var matched = _recent.Where(frame => frame.ProcessId == pid).ToArray();
            _recent.Clear();
            foreach (var frame in matched) _recent.Enqueue(frame);
            _latestQpc = matched.Select(frame => frame.Qpc).DefaultIfEmpty().Max();
            _lastDelivery = _latestQpc == 0 ? 0 : Stopwatch.GetTimestamp();
            _onFrame = onFrame;
            Volatile.Write(ref _includeRaw, includeRaw);
        }
    }

    public void ReplayAndSubscribe(long begin, Action<GameFrameEvent> replay, Action subscribe)
    {
        lock (_framesGate)
        {
            foreach (var frame in _recent)
                if (frame.Qpc >= begin) replay(frame);
            subscribe();
            _captureStartupFields = false;
        }
    }

    private ProcessStartInfo CreateStartInfo() => new(_binary)
    {
        CreateNoWindow = true,
        UseShellExecute = false,
        RedirectStandardOutput = true,
        RedirectStandardError = true
    };

    private async Task ReadFramesAsync()
    {
        try
        {
            PresentMonCsv? csv = null;
            while (await _process.StandardOutput.ReadLineAsync().ConfigureAwait(false) is string line)
            {
                if (line.TrimStart('\uFEFF').StartsWith("Application,", StringComparison.OrdinalIgnoreCase))
                {
                    csv = new PresentMonCsv(line);
                    _hasHeader = true;
                    continue;
                }
                if (csv == null || line.Length == 0) continue;
                int applicationEnd = line.IndexOf(',');
                if (applicationEnd < 0) continue;
                if (_watchFiveM && _targetPid == 0 && !FiveMGameProcess.IsRenderer(line[..applicationEnd])) continue;
                if (!csv.TryRead(line, 0, out var item) || item == null)
                {
                    Interlocked.Increment(ref _rejectedRows);
                    continue;
                }

                lock (_framesGate)
                {
                    if (_targetPid != 0 && item.ProcessId != _targetPid) continue;
                    item = WithFrameInterval(item);
                    if (_captureStartupFields || Volatile.Read(ref _includeRaw)?.Invoke() == true)
                        item = item with { Frame = item.Frame with
                        {
                            PresentMonFields = csv.ReadAllFields(line),
                            DeliveryDelayMs = (Stopwatch.GetTimestamp() - item.Qpc) * (1000d / Stopwatch.Frequency)
                        } };
                    _recent.Enqueue(item);
                    _latestQpc = Math.Max(_latestQpc, item.Qpc);
                    _lastDelivery = Stopwatch.GetTimestamp();
                    long cutoff = _latestQpc - 30 * Stopwatch.Frequency;
                    while (_recent.TryPeek(out var first) && (first.Qpc < cutoff || _recent.Count > MaxRecent))
                        _recent.Dequeue();
                    _onFrame?.Invoke(item);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or FormatException)
        {
            _readFailure = ex.Message;
        }
    }

    private GameFrameEvent WithFrameInterval(GameFrameEvent item)
    {
        if (!IsApplicationFrame(item.Frame)) return item;
        var key = (item.ProcessId, item.Frame.SwapChain);
        long previous = _lastApplicationFrame.GetValueOrDefault(key);
        if (item.Qpc > previous)
        {
            if (_lastApplicationFrame.Count >= 512 && previous == 0) _lastApplicationFrame.Clear();
            _lastApplicationFrame[key] = item.Qpc;
        }
        if (item.Frame.PresentIntervalMs is double interval && ValidInterval(interval) || previous == 0 || item.Qpc <= previous)
            return item;
        double elapsed = (item.Qpc - previous) * (1000d / Stopwatch.Frequency);
        return !ValidInterval(elapsed) ? item : item with
        {
            Frame = item.Frame with { PresentIntervalMs = elapsed, PresentIntervalSource = "differenceBetweenApplicationQpc" }
        };
    }

    public GameFrameStats Summarize(long begin, long end)
        => Summarize(DominantFrames(begin, end));

    public (long FrameQpc, bool Fresh, GameFrameStats Stats) Live(long now)
    {
        long latest, delivery;
        lock (_framesGate) { latest = _latestQpc; delivery = _lastDelivery; }
        bool fresh = latest > 0 && now - delivery <= Stopwatch.Frequency * 3 && now - latest <= Stopwatch.Frequency * 6;
        return (latest, fresh, fresh ? Summarize(latest - Stopwatch.Frequency + 1, latest + 1) : Empty);
    }

    internal static readonly GameFrameStats Empty = new(null, 0, 0, 0, null, null, null, null, null, null);

    internal static GameFrameStats Summarize(GameFrameEvent[] frames)
    {
        if (frames.Length == 0) return Empty;
        var chain = frames.Select(item => item.Frame).ToArray();
        var application = chain.Where(IsApplicationFrame).ToArray();

        double[] presents = application.Select(frame => frame.PresentIntervalMs).OfType<double>().Where(ValidInterval).Order().ToArray();
        double[] displays = chain.Where(frame => frame.Displayed != false)
            .Select(frame => frame.DisplayIntervalMs).OfType<double>().Where(ValidInterval).ToArray();
        double? mean = presents.Length == 0 ? null : presents.Average();
        return new(chain[0].SwapChain, chain.Length, presents.Length, displays.Length,
            mean is double interval ? 1000 / interval : null,
            displays.Length == 0 ? null : 1000 / displays.Average(), mean,
            presents.Length == 0 ? null : presents[(int)Math.Ceiling(presents.Length * .95) - 1],
            presents.Length == 0 ? null : presents[^1],
            chain.Any(frame => frame.Displayed.HasValue) ? chain.Count(frame => frame.Displayed == false) : null,
            chain.LastOrDefault(frame => frame.Runtime != null)?.Runtime,
            chain.Length - application.Length, Mean(application, frame => frame.GpuBusyMs),
            Mean(application, frame => frame.CpuBusyMs), Mean(application, frame => frame.GpuTimeMs));

        static double? Mean(GameFrame[] data, Func<GameFrame, double?> value) => data.Select(value).Average();
    }

    internal GameFrameEvent[] DominantFrames(long begin, long end)
    {
        GameFrameEvent[] frames;
        lock (_framesGate)
            frames = _recent.Where(item => item.Qpc >= begin && item.Qpc < end).ToArray();
        return SelectDominant(frames);
    }

    internal static GameFrameEvent[] SelectDominant(GameFrameEvent[] frames) =>
        frames.GroupBy(item => item.Frame.SwapChain)
            .OrderByDescending(group => group.Any(item => IsApplicationFrame(item.Frame) && item.Frame.PresentIntervalMs is double ms && ValidInterval(ms)))
            .ThenByDescending(group => group.Count(item => item.Frame.Displayed == true))
            .ThenByDescending(group => group.Count()).FirstOrDefault()?.OrderBy(frame => frame.Qpc).ToArray() ?? [];

    internal static bool IsApplicationFrame(GameFrame frame) => frame.FrameType is null or
        "Application" or "NotSet" or "Unspecified" or "Repeated";

    internal static bool ValidInterval(double value) => double.IsFinite(value) && value is >= .001 and <= 10_000;

    public string? ReadFailure()
    {
        if (_readFailure != null) return _readFailure;
        if (!_process.HasExited || _process.ExitCode == 0) return null;
        string details = _readError.IsCompletedSuccessfully ? _readError.Result.Trim() : "";
        if (details.Contains("access denied", StringComparison.OrdinalIgnoreCase) || _process.ExitCode == 6 && details.Length == 0)
            return "O Windows negou acesso à sessão ETW. Execute o PR Performance como administrador ou com uma conta do grupo Performance Log Users.";
        return details.Length > 0 ? details[..Math.Min(details.Length, 600)] : $"PresentMon encerrou com código {_process.ExitCode}.";
    }

    public void Dispose()
    {
        try
        {
            if (!_process.HasExited)
            {
                var info = CreateStartInfo();
                foreach (string arg in new[] { "--session_name", _sessionName, "--terminate_existing_session" })
                    info.ArgumentList.Add(arg);
                using var stop = Process.Start(info);
                if (stop != null && !stop.WaitForExit(1500)) stop.Kill();
                if (!_process.WaitForExit(1500)) _process.Kill();
            }
            _reader.Wait(TimeSpan.FromSeconds(1));
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or AggregateException) { }
        finally { _process.Dispose(); }
    }
}

internal sealed class PresentMonCsv
{
    private readonly Dictionary<string, int> _columns;
    private readonly string _clock;
    private readonly bool _clockMilliseconds;

    public PresentMonCsv(string header)
    {
        _columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        string[] fields = header.TrimStart('\uFEFF').Split(',');
        for (int i = 0; i < fields.Length; i++)
            if (!_columns.TryAdd(fields[i].Trim(), i)) throw new FormatException("O PresentMon retornou colunas duplicadas.");
        _clock = new[] { "TimeInQPC", "CPUStartQPC", "CPUStartQPCTimeInMs", "CPUStartTimeInMs" }
            .FirstOrDefault(_columns.ContainsKey) ?? "";
        _clockMilliseconds = _clock.EndsWith("InMs", StringComparison.OrdinalIgnoreCase);
        if (!_columns.ContainsKey(_clock) || !_columns.ContainsKey("ProcessID") || !_columns.ContainsKey("SwapChainAddress"))
            throw new FormatException("O PresentMon não retornou as colunas de processo, swap chain e relógio esperadas.");
    }

    public bool TryRead(string line, int pid, out GameFrameEvent? item)
    {
        item = null;
        // The helper writes the executable name unquoted. There are no variable-width text fields after it.
        var values = line.Split(',');
        int offset = values.Length - _columns.Count;
        if (offset < 0 || !int.TryParse(Text("ProcessID"), out int processId) || processId <= 0 || pid != 0 && processId != pid ||
            Text("SwapChainAddress") is not string chain) return false;
        long qpc;
        if (_clockMilliseconds)
        {
            if (Number(_clock) is not double ms || ms <= 0 || ms >= long.MaxValue / (Stopwatch.Frequency / 1000.0)) return false;
            qpc = (long)Math.Round(ms * (Stopwatch.Frequency / 1000.0));
        }
        else if (!long.TryParse(Text(_clock), NumberStyles.Integer, CultureInfo.InvariantCulture, out qpc) || qpc <= 0) return false;

        double? untilDisplayed = Number("MsUntilDisplayed") ?? Number("DisplayLatency");
        double? displayedTime = Number("DisplayedTime");
        bool? displayed = Text("Dropped") switch
        {
            "0" => true,
            "1" => false,
            _ when _columns.ContainsKey("MsUntilDisplayed") => untilDisplayed is > 0 || Positive("MsBetweenDisplayChange").HasValue,
            _ when _columns.ContainsKey("DisplayedTime") => displayedTime > 0,
            _ => null
        };
        double? interval = Positive("MsBetweenPresents");
        string? intervalField = "MsBetweenPresents";
        if (interval == null)
        {
            interval = Positive("MsBetweenAppStart");
            intervalField = "MsBetweenAppStart";
        }
        if (interval == null)
        {
            interval = Positive("FrameTime");
            intervalField = interval.HasValue ? "FrameTime" : null;
        }
        item = new(qpc, new GameFrame(chain, Text("PresentRuntime") ?? Text("Runtime"), Text("PresentMode"), Text("FrameType"),
            interval,
            Positive("MsBetweenDisplayChange") ?? Positive("DisplayedTime"), untilDisplayed,
            Number("MsCPUBusy") ?? Number("CPUBusy"), Number("MsCPUWait") ?? Number("CPUWait"),
            Number("MsGPUTime") ?? Number("GPUTime"), Number("MsGPUBusy") ?? Number("GPUBusy"), Number("MsGPUWait") ?? Number("GPUWait"),
            Number("MsInPresentAPI"), int.TryParse(Text("SyncInterval"), out int sync) ? sync : null, displayed)
            { PresentIntervalSource = intervalField }, processId);
        return true;

        string? Text(string name) => _columns.TryGetValue(name, out int index) && values[index + offset].Trim() is { Length: > 0 } value && value != "NA"
            ? value : null;
        double? Number(string name) => double.TryParse(Text(name), NumberStyles.Float, CultureInfo.InvariantCulture, out double value) &&
            double.IsFinite(value) && value >= 0 ? value : null;
        double? Positive(string name) => Number(name) is double value && value > 0 ? value : null;
    }

    internal Dictionary<string, string?> ReadAllFields(string line)
    {
        var values = line.Split(',');
        int offset = values.Length - _columns.Count;
        return _columns.ToDictionary(column => column.Key, column =>
        {
            string value = column.Value == 0 && offset > 0 ? string.Join(',', values.Take(offset + 1))
                : values[column.Value + offset].Trim();
            return value.Length == 0 || value.Equals("NA", StringComparison.OrdinalIgnoreCase) ? null : value;
        }, StringComparer.OrdinalIgnoreCase);
    }
}
