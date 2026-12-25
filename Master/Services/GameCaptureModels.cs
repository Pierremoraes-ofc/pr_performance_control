using System.Diagnostics;
using System.ComponentModel;
using Master.Services.Hardware;

namespace Master.Services;

internal sealed record GameTarget(int ProcessId, string ProcessName, string WindowTitle, DateTime StartTimeUtc)
{
    public override string ToString() => $"{WindowTitle} — {ProcessName} ({ProcessId})";

    public Process Open()
    {
        var process = Process.GetProcessById(ProcessId);
        try
        {
            if (process.StartTime.ToUniversalTime() == StartTimeUtc) return process;
            throw new InvalidOperationException("O processo selecionado mudou. Atualize a lista de jogos.");
        }
        catch
        {
            process.Dispose();
            throw;
        }
    }

    public static GameTarget[] ListWindows()
    {
        var targets = new List<GameTarget>();
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                try
                {
                    if (process.Id == Environment.ProcessId) continue;
                    string name = process.ProcessName;
                    bool isFiveMGame = FiveMGameProcess.IsRenderer(name);
                    if (!isFiveMGame && process.MainWindowHandle == IntPtr.Zero) continue;
                    string title = process.MainWindowTitle;
                    if (isFiveMGame || !string.IsNullOrWhiteSpace(title))
                        targets.Add(new GameTarget(process.Id, name, string.IsNullOrWhiteSpace(title) ? "FiveM • jogo" : title,
                            process.StartTime.ToUniversalTime()));
                }
                catch (Exception ex) when (ex is Win32Exception or InvalidOperationException) { }
            }
        }
        return targets.OrderBy(target => target.WindowTitle, StringComparer.CurrentCultureIgnoreCase).ToArray();
    }
}

internal sealed record GameFrame(
    string SwapChain, string? Runtime, string? PresentMode, string? FrameType,
    double? PresentIntervalMs, double? DisplayIntervalMs, double? DisplayLatencyMs,
    double? CpuBusyMs, double? CpuWaitMs, double? GpuTimeMs, double? GpuBusyMs, double? GpuWaitMs,
    double? PresentApiMs, int? SyncInterval, bool? Displayed)
{
    public Dictionary<string, string?>? PresentMonFields { get; init; }
    public string? PresentIntervalSource { get; init; }
    public double? DeliveryDelayMs { get; init; }
}

internal sealed record GameFrameEvent(long Qpc, GameFrame Frame, int ProcessId = 0);

internal sealed record GameFrameStats(
    string? SwapChain, int FrameRecords, int ApplicationPresentIntervals, int DisplayIntervals,
    double? ApplicationFps, double? DisplayFps, double? MeanPresentIntervalMs,
    double? P95PresentIntervalMs, double? MaxPresentIntervalMs, int? FramesNotDisplayed, string? Runtime = null,
    int GeneratedFrames = 0, double? MeanGpuBusyMs = null, double? MeanCpuBusyMs = null, double? MeanGpuTimeMs = null);

internal sealed record GameWindowState(string State, int? ForegroundProcessId, string? ForegroundProcessName);

internal sealed record GameWindowEvent(string Source, GameWindowState Window,
    int? EventProcessId = null, string? EventProcessName = null);

internal sealed record GameGpuSample(
    string AdapterLuid, double? Process3dEnginePercent, double? ProcessComputeEnginePercent,
    long? ProcessDedicatedBytes, long? ProcessSharedBytes, long? AdapterDedicatedBytes,
    double? Adapter3dEnginePercent, double? OtherProcesses3dEnginePercent);

internal sealed record GameHardwareSample(
    double? SystemCpuPercent, double? GameCpuPercentOfSystem, long? GameWorkingSetBytes,
    ulong? SystemMemoryTotalBytes, ulong? SystemMemoryAvailableBytes, GameGpuSample[] Graphics,
    GameComponentSnapshot? Components = null, WireViewSnapshot? WireView = null);

internal sealed record GameInterval(
    double WindowStartElapsedMs, double WindowEndElapsedMs, GameWindowState Window,
    bool WindowStateChangedDuringInterval, GameFrameStats Frames, GameHardwareSample? Hardware, GameSessionFps MonitoringSessionFps);

internal sealed record GameWindowsEvent(string Channel, string? Provider, int EventId, byte? Level,
    long? RecordId, int? EmitterProcessId, DateTimeOffset TimestampUtc, Dictionary<string, string>? Details);
