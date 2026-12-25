using System.Diagnostics;

namespace Master.Services;

internal static class MediaWidgetPlayback
{
    private static readonly Dictionary<Action, bool> Consumers = new();
    private static System.Windows.Forms.Timer? _timer;
    private static MediaPlayback? _current;
    private static long _sampledAt, _nextRead, _nextDraw, _revision;
    private static bool _reading, _sending, _showWave;

    public static MediaPlayback? Current => _current;
    public static float[] Signal { get; private set; } = [];

    public static double Position
    {
        get
        {
            if (_current is not { Position: >= 0 } state) return -1;
            double position = state.Position + (state.State == MediaPlaybackState.Playing ? Stopwatch.GetElapsedTime(_sampledAt).TotalSeconds : 0);
            return state.Duration > 0 ? Math.Min(position, state.Duration) : position;
        }
    }

    public static void Subscribe(Action render, bool showWave)
    {
        Consumers[render] = showWave;
        if (_timer == null)
        {
            _timer = new System.Windows.Forms.Timer { Interval = 40 };
            _timer.Tick += (_, _) => Tick();
        }
        if (!_timer.Enabled) { _nextRead = 0; _timer.Start(); }
    }

    public static void Unsubscribe(Action render)
    {
        Consumers.Remove(render);
        if (Consumers.Count != 0) return;
        _revision++;
        _timer?.Stop();
        SetWaveSubscription(false);
        _current = null;
    }

    private static void Tick()
    {
        long now = Environment.TickCount64;
        if (now >= _nextRead && !_reading && !_sending) _ = RefreshAsync();

        bool showWave = _current?.State == MediaPlaybackState.Playing && Consumers.Values.Any(requested => requested);
        SetWaveSubscription(showWave);
        if (now < _nextDraw) return;
        _nextDraw = now + 250;
        DrawConsumers();
    }

    private static void SetWaveSubscription(bool active)
    {
        if (_showWave == active) return;
        _showWave = active;
        if (active) DesktopAudioWave.Subscribe(DrawWave);
        else
        {
            DesktopAudioWave.Unsubscribe(DrawWave);
            Signal = [];
        }
        _nextDraw = 0;
    }

    private static void DrawWave()
    {
        var levels = DesktopAudioWave.Current;
        const int mediaBars = 48;
        int count = Math.Min(mediaBars, levels.Length);
        var signal = new float[count];
        for (int i = 0; i < count; i++)
            signal[i] = AudioWaveLevel.Compress(levels[levels.Length - count + i].Full);
        Signal = signal;
        DrawConsumers();
    }

    private static void DrawConsumers()
    {
        foreach (var render in Consumers.Keys.ToArray()) render();
    }

    private static async Task RefreshAsync()
    {
        _reading = true;
        long revision = _revision;
        try
        {
            var windows = await WindowsMediaPlayback.ReadAsync();
            MediaPlayback? selected = windows;
            if (windows?.State != MediaPlaybackState.Playing)
                selected = Select(windows, await VlcWindowPlayback.ReadAsync(), _current?.Source);

            if (revision != _revision) return;
            _current = selected;
            _sampledAt = Stopwatch.GetTimestamp();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Media Player widget] {ex.Message}");
            if (revision == _revision) _current = null;
        }
        finally
        {
            _reading = false;
            if (revision == _revision) _nextRead = Environment.TickCount64 + 800;
        }
    }

    internal static MediaPlayback? Select(MediaPlayback? system, MediaPlayback? vlc, MediaPlayerSource? current)
    {
        if (system?.State == MediaPlaybackState.Playing) return system;
        if (vlc?.State == MediaPlaybackState.Playing) return vlc;
        if (system?.Source == MediaPlayerSource.Vlc) return system;
        if (current == MediaPlayerSource.Vlc && vlc != null) return vlc;
        return system ?? vlc;
    }

    public static async Task SendAsync(MediaCommand command)
    {
        if (_sending || _current is not { } state || !state.Can(command)) return;
        _sending = true;
        _revision++;
        try
        {
            if (state.Session is string session) await WindowsMediaPlayback.SendAsync(session, command);
            else await VlcWindowPlayback.SendAsync(state, command);
        }
        catch (Exception ex) { Debug.WriteLine($"[Media Player widget] {ex.Message}"); }
        finally { _sending = false; _nextRead = 0; }
    }
}
