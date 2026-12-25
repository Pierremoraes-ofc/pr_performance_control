using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Master.Services;

internal sealed class GameWindowTracker : IDisposable
{
    private const uint SystemAlert = 0x0002;
    private const uint ForegroundEvent = 0x0003;
    private const uint MinimizeStart = 0x0016;
    private const uint MinimizeEnd = 0x0017;
    private readonly object _gate = new();
    private readonly List<(long Qpc, GameWindowState State)> _history = new();
    private readonly Process _target;
    private readonly int _targetPid;
    private readonly Action<long, string, GameWindowEvent> _onEvent;
    private readonly WinEventCallback _callback;
    private readonly IntPtr _focusHook, _minimizeHook;
    private IntPtr _targetWindow;
    private int _previousForegroundPid;
    private string? _previousForegroundName;
    private long _nextWindowLookup;

    public bool FocusEventsAvailable => _focusHook != IntPtr.Zero;
    public bool MinimizeEventsAvailable => _minimizeHook != IntPtr.Zero;
    public IntPtr WindowHandle => _targetWindow;

    public GameWindowTracker(Process target, Action<long, string, GameWindowEvent> onEvent)
    {
        _target = target;
        _targetPid = target.Id;
        _onEvent = onEvent;
        _callback = OnWindowEvent;
        Refresh();
        _focusHook = SetWinEventHook(SystemAlert, ForegroundEvent, IntPtr.Zero, _callback, 0, 0, 0);
        _minimizeHook = SetWinEventHook(MinimizeStart, MinimizeEnd, IntPtr.Zero, _callback, (uint)_targetPid, 0, 0);
    }

    public void Refresh() => Observe(Stopwatch.GetTimestamp(), GetForegroundWindow(), "windowPoll", null);

    public (GameWindowState State, bool Changed) Context(long from, long until)
    {
        lock (_gate)
        {
            var state = _history[0].State;
            bool changed = false;
            string? previousState = null;
            foreach (var entry in _history)
            {
                if (entry.Qpc > until) break;
                if (entry.Qpc >= from && previousState != null && previousState != entry.State.State) changed = true;
                state = entry.State;
                previousState = state.State;
            }
            return (state, changed);
        }
    }

    public Rectangle? ForegroundBounds()
    {
        if (_targetWindow == IntPtr.Zero || IsIconic(_targetWindow) || GetProcessId(GetForegroundWindow()) != _targetPid ||
            !GetClientRect(_targetWindow, out var client)) return null;
        var topLeft = new Point(client.Left, client.Top);
        if (!ClientToScreen(_targetWindow, ref topLeft) || client.Right <= client.Left || client.Bottom <= client.Top) return null;
        return new Rectangle(topLeft.X, topLeft.Y, client.Right - client.Left, client.Bottom - client.Top);
    }

    private void OnWindowEvent(IntPtr hook, uint eventId, IntPtr window, int objectId, int childId, uint threadId, uint eventTime)
    {
        if (eventId is MinimizeStart or MinimizeEnd &&
            (objectId != 0 || childId != 0 || (_targetWindow != IntPtr.Zero && window != _targetWindow))) return;
        uint ageMs = unchecked((uint)Environment.TickCount - eventTime);
        long timestamp = Stopwatch.GetTimestamp();
        if (ageMs < 60_000) timestamp -= (long)(ageMs * (Stopwatch.Frequency / 1000.0));
        if (eventId == SystemAlert)
        {
            int emitter = GetProcessId(window);
            _onEvent(timestamp, "desktopAlert", new GameWindowEvent("winEventSystemAlert",
                Context(timestamp, timestamp).State, emitter == 0 ? null : emitter, ReadProcessName(emitter)));
        }
        else if (eventId == ForegroundEvent) Observe(timestamp, window, "winEventForeground", null);
        else Observe(timestamp, GetForegroundWindow(), eventId == MinimizeStart ? "winEventMinimizeStart" : "winEventRestoreStart", eventId == MinimizeStart);
    }

    private void Observe(long qpc, IntPtr foreground, string source, bool? minimizing)
    {
        long now = Stopwatch.GetTimestamp();
        int foregroundPid = GetProcessId(foreground);
        if (foregroundPid == _targetPid && IsWindow(foreground)) _targetWindow = foreground;
        if ((_targetWindow == IntPtr.Zero || !IsWindow(_targetWindow)) && now >= _nextWindowLookup)
        {
            _nextWindowLookup = now + Stopwatch.Frequency;
            try
            {
                _target.Refresh();
                _targetWindow = _target.MainWindowHandle;
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception) { _targetWindow = IntPtr.Zero; }
        }

        if (foregroundPid != _previousForegroundPid)
        {
            _previousForegroundPid = foregroundPid;
            _previousForegroundName = ReadProcessName(foregroundPid);
        }
        string state = _targetWindow == IntPtr.Zero || !IsWindow(_targetWindow) ? "windowUnavailable" :
            (minimizing ?? IsIconic(_targetWindow)) ? "minimized" : foregroundPid == _targetPid ? "foreground" : "background";
        var current = new GameWindowState(state, foregroundPid == 0 ? null : foregroundPid, _previousForegroundName);
        string kind;
        lock (_gate)
        {
            var previous = _history.Count == 0 ? null : _history[^1].State;
            if (previous == current) return;
            if (_history.Count > 0) qpc = Math.Max(qpc, _history[^1].Qpc);
            kind = state != previous?.State ? "gameWindowState" : "foregroundProcessChanged";
            _history.Add((qpc, current));
            while (_history.Count > 1 && _history[1].Qpc < now - 10 * Stopwatch.Frequency)
                _history.RemoveAt(0);
        }
        _onEvent(qpc, kind, new GameWindowEvent(source, current));
    }

    private static int GetProcessId(IntPtr window)
    {
        if (window == IntPtr.Zero) return 0;
        GetWindowThreadProcessId(window, out uint id);
        return (int)id;
    }

    private static string? ReadProcessName(int pid)
    {
        if (pid <= 0) return null;
        try { using var process = Process.GetProcessById(pid); return process.ProcessName; }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception) { return null; }
    }

    public void Dispose()
    {
        if (_focusHook != IntPtr.Zero) UnhookWinEvent(_focusHook);
        if (_minimizeHook != IntPtr.Zero) UnhookWinEvent(_minimizeHook);
    }

    private delegate void WinEventCallback(IntPtr hook, uint eventId, IntPtr window, int objectId, int childId, uint threadId, uint time);

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")] private static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr module, WinEventCallback callback, uint process, uint thread, uint flags);
    [DllImport("user32.dll")] private static extern bool UnhookWinEvent(IntPtr hook);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
    [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr window);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr window, out Rect rect);
    [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr window, ref Point point);
}
