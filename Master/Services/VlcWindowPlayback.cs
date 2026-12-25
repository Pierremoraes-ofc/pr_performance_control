using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Automation;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace Master.Services;

internal static class VlcWindowPlayback
{
    private const uint AppCommandMessage = 0x0319;
    private const MediaControls Transport = MediaControls.Play | MediaControls.Pause | MediaControls.Stop | MediaControls.Previous | MediaControls.Next;
    public static Task<MediaPlayback?> ReadAsync() => Task.Run(Read);

    private static MediaPlayback? Read()
    {
        var processes = new Dictionary<int, nint>();
        foreach (var process in Process.GetProcessesByName("vlc"))
        {
            using (process)
            {
                int pid = process.Id;
                try { processes[pid] = process.MainWindowHandle; }
                catch (Exception ex) when (ex is Win32Exception or InvalidOperationException) { processes[pid] = 0; }
            }
        }
        if (processes.Count == 0) return null;

        var windows = new List<(int Process, nint Handle, string Caption)>();
        var text = new StringBuilder(1024);
        var className = new StringBuilder(256);
        EnumWindows((window, _) =>
        {
            GetWindowThreadProcessId(window, out uint pid);
            if (!processes.TryGetValue((int)pid, out nint mainWindow) || GetWindowText(window, text, text.Capacity) <= 0)
                return true;

            // The same process also creates hidden windows for its tray icon and global hotkeys.
            if (window != mainWindow)
            {
                if (GetClassName(window, className, className.Capacity) <= 0) return true;
                string windowClass = className.ToString();
                if (!windowClass.StartsWith("Qt", StringComparison.Ordinal) ||
                    !windowClass.Contains("QWindow", StringComparison.Ordinal)) return true;
            }
            if (TryReadCaption(text.ToString(), out string caption)) windows.Add(((int)pid, window, caption));
            return true;
        }, 0);

        // VLC can also be configured to omit its name from the window title.
        foreach (var (pid, window) in processes)
        {
            if (window != 0 && !windows.Any(entry => entry.Process == pid) &&
                GetWindowThreadProcessId(window, out uint owner) != 0 && owner == pid &&
                GetWindowText(window, text, text.Capacity) > 0)
                windows.Add((pid, window, text.ToString().Trim()));
        }
        if (windows.Count == 0) return null;

        var active = GetActiveAudioProcesses(windows.Select(entry => entry.Process).ToHashSet());
        nint foreground = GetForegroundWindow();
        var selected = windows.OrderByDescending(entry => active.Contains(entry.Process))
            .ThenByDescending(entry => entry.Handle == foreground)
            .ThenByDescending(entry => entry.Caption.Length > 0).First();
        var playback = ReadAccessibleControls(selected.Handle);
        bool playing = playback.Playing ?? active.Contains(selected.Process);
        var state = playing ? MediaPlaybackState.Playing :
            selected.Caption.Length > 0 ? MediaPlaybackState.Paused : MediaPlaybackState.Stopped;
        return new MediaPlayback(selected.Caption, "", state,
            playback.Position, playback.Duration, Transport, MediaPlayerSource.Vlc, Window: selected.Handle, ProcessId: selected.Process);
    }

    internal static bool TryReadCaption(string title, out string caption)
    {
        title = title.Trim();
        int delimiter = title.LastIndexOf(" - ", StringComparison.Ordinal);
        if (delimiter >= 0 && IsPlayerName(title[(delimiter + 3)..]))
        {
            caption = title[..delimiter].TrimEnd();
            return true;
        }
        caption = "";
        return IsPlayerName(title);

        static bool IsPlayerName(string text) =>
            text.Equals("VLC", StringComparison.OrdinalIgnoreCase) ||
            text.StartsWith("VLC ", StringComparison.OrdinalIgnoreCase) ||
            text.EndsWith(" VLC", StringComparison.OrdinalIgnoreCase);
    }

    private static HashSet<int> GetActiveAudioProcesses(HashSet<int> wanted)
    {
        var result = new HashSet<int>();
        try
        {
            using var devices = new MMDeviceEnumerator();
            using var output = devices.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            var sessions = output.AudioSessionManager.Sessions;
            for (int i = 0; i < sessions.Count; i++)
            {
                using var session = sessions[i];
                int pid = (int)session.GetProcessID;
                if (wanted.Contains(pid) && session.State == AudioSessionState.AudioSessionStateActive) result.Add(pid);
            }
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException or UnauthorizedAccessException) { }
        return result;
    }

    private static (bool? Playing, double Position, double Duration) ReadAccessibleControls(nint window)
    {
        bool? playing = null;
        var times = new List<double>(2);
        double duration = 0;
        if (SendMessageTimeout(window, 0, 0, 0, 2, 150, out _) == 0) return (null, -1, 0);
        try
        {
            var root = AutomationElement.FromHandle(window);
            var conditions = new OrCondition(new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text));
            var controls = root.FindAll(TreeScope.Descendants, conditions);
            for (int i = 0; i < Math.Min(controls.Count, 100); i++)
            {
                var info = controls[i].Current;
                string name = (info.Name ?? "").Trim();
                if (info.ControlType == ControlType.Button)
                {
                    if (HasVerb(name, "Pause", "Pausar", "Pausa", "Mettre en pause")) playing = true;
                    else if (playing == null && HasVerb(name, "Play", "Reproduzir", "Reproducir", "Lecture", "Lire")) playing = false;
                }
                else if (duration == 0)
                {
                    string[] parts = name.Split('/', 2, StringSplitOptions.TrimEntries);
                    if (parts.Length == 2 && ParseTimeLabel(parts[1]) is double total &&
                        ParseElapsedTime(parts[0], total) is double elapsed)
                    {
                        times.Clear();
                        times.Add(elapsed);
                        duration = total;
                    }
                    else if (times.Count < 2 && ParseTimeLabel(name) is double seconds)
                        times.Add(seconds);
                }
            }
        }
        catch (Exception ex) when (ex is ElementNotAvailableException or InvalidOperationException or COMException or UnauthorizedAccessException) { }
        return (playing, times.Count > 0 ? times[0] : -1,
            duration > 0 ? duration : times.Count == 2 && times[1] >= times[0] ? times[1] : 0);

        static bool HasVerb(string name, params string[] options) => options.Any(verb =>
            name.Equals(verb, StringComparison.OrdinalIgnoreCase) || name.StartsWith(verb + " (", StringComparison.OrdinalIgnoreCase));
    }

    private static double? ParseElapsedTime(string label, double total)
    {
        bool remaining = label.StartsWith('-') || label.StartsWith('−');
        double? seconds = ParseTimeLabel(remaining ? label[1..].TrimStart() : label);
        return seconds is double time && time <= total ? remaining ? total - time : time : null;
    }

    internal static double? ParseTimeLabel(string label)
    {
        if (label.Length is < 4 or > 12) return null;
        string[] parts = label.Split(':');
        if (parts.Length is < 2 or > 3 || parts[^1].Length != 2) return null;
        double result = 0;
        for (int i = 0; i < parts.Length; i++)
        {
            if (!int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out int value) ||
                value >= (i == 0 ? 1000 : 60)) return null;
            result = result * 60 + value;
        }
        return result;
    }

    public static Task<bool> SendAsync(MediaPlayback playback, MediaCommand command) => Task.Run(() =>
    {
        if (playback.Window == 0 || GetWindowThreadProcessId(playback.Window, out uint pid) == 0 || pid != playback.ProcessId) return false;
        return SendMessageTimeout(playback.Window, AppCommandMessage, playback.Window, AppCommand(command) << 16, 3, 700, out nint result) != 0 && result != 0;
    });

    internal static int AppCommand(MediaCommand command) => command switch
    {
        MediaCommand.Play => 46, MediaCommand.Pause => 47, MediaCommand.Stop => 13, MediaCommand.Previous => 12, _ => 11
    };

    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    private delegate bool WindowCallback(nint window, nint data);
    [DllImport("user32.dll")]
    private static extern bool EnumWindows(WindowCallback callback, nint data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(nint window, StringBuilder text, int maxCount);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(nint window, StringBuilder className, int maxCount);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint window, out uint processId);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint SendMessageTimeout(nint window, uint message, nint wParam, nint lParam, uint flags, uint timeout, out nint result);
}
