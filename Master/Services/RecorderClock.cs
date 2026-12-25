using System.Diagnostics;

namespace Master.Services;

internal sealed class RecorderClock
{
    internal const int SampleRate = 48_000;
    internal const int VideoFps = 30;
    internal const int SamplesPerVideoFrame = SampleRate / VideoFps;
    private readonly object _gate = new();
    private readonly Queue<Run> _completed = new();
    private Run? _current;
    private long _elapsed;
    private bool _started, _stopped, _muted, _paused;

    private readonly record struct Run(long Wall, long Offset, long Length, bool MicMuted);
    internal readonly record struct Slice(long Wall, int Offset, int Count, bool MicMuted);

    internal static long Now => (long)((Int128)Stopwatch.GetTimestamp() * SampleRate / Stopwatch.Frequency);
    internal static double PacketTime(long qpc100ns) => qpc100ns * (SampleRate / 10_000_000d);

    internal void Start(long wall)
    {
        lock (_gate)
        {
            if (_stopped) return;
            _started = true;
            if (!_paused) _current = new(wall, 0, 0, _muted);
        }
    }

    internal void Pause(long wall)
    {
        lock (_gate)
        {
            _paused = true;
            CloseRun(wall);
        }
    }

    internal void Resume(long wall)
    {
        lock (_gate)
        {
            if (!_paused || _stopped) return;
            _paused = false;
            if (_started) _current = new(wall, _elapsed, 0, _muted);
        }
    }

    internal void Mute(long wall, bool mute)
    {
        lock (_gate)
        {
            if (_muted == mute) return;
            _muted = mute;
            if (_current == null) return;
            CloseRun(wall);
            _current = new(wall, _elapsed, 0, mute);
        }
    }

    internal void Stop(long wall)
    {
        lock (_gate)
        {
            _stopped = true;
            CloseRun(wall);
        }
    }

    private void CloseRun(long wall)
    {
        if (_current is not { } run) return;
        long length = Math.Max(0, wall - run.Wall);
        if (length > 0) _completed.Enqueue(run with { Length = length });
        _elapsed += length;
        _current = null;
    }

    internal bool Paused { get { lock (_gate) return _paused; } }
    internal bool Muted { get { lock (_gate) return _muted; } }

    internal long Elapsed(long wall)
    {
        lock (_gate)
        {
            foreach (var entry in _completed)
                if (wall < entry.Wall + entry.Length)
                    return entry.Offset + Math.Max(0, wall - entry.Wall);
            return _current is { } run ? _elapsed + Math.Max(0, wall - run.Wall) : _elapsed;
        }
    }

    internal List<Slice> Slices(long start, int count, long wall)
    {
        lock (_gate)
        {
            while (_completed.TryPeek(out var run) && run.Offset + run.Length <= start) _completed.Dequeue();
            var result = new List<Slice>(2);
            foreach (var entry in _completed)
            {
                if (entry.Offset >= start + count) break;
                Add(entry);
            }
            if (_current is { } open) Add(open with { Length = Math.Max(0, wall - open.Wall) });
            return result;

            void Add(Run entry)
            {
                long first = Math.Max(start, entry.Offset);
                long end = Math.Min(start + count, entry.Offset + entry.Length);
                if (end <= first) return;
                result.Add(new(entry.Wall + first - entry.Offset, (int)(first - start), (int)(end - first), entry.MicMuted));
            }
        }
    }
}
