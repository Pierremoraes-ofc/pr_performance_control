using System.Diagnostics;

namespace Master.Services;

internal sealed record GameSessionFps(long Frames, double? Average, double? Minimum, double? Maximum,
    double? Low1, double? LowPoint1, double? MedianMs = null, double? P95Ms = null,
    double? P99Ms = null, double? P999Ms = null, double? MaxMs = null, double ObservedFrameTimeMs = 0);

internal sealed class GameSessionFpsAccumulator
{
    private readonly SortedDictionary<int, (long Count, double Milliseconds)> _histogram = new();
    private static readonly double BucketStep = Math.Log(1.005);
    private long _frames;
    private double _milliseconds;
    private double? _minimum, _maximum;
    private double _maxMs;

    public void AddWindow(GameFrameEvent[] frames, Func<long, long, bool> hasWindowTransition)
    {
        int count = 0;
        double time = 0;
        foreach (var sample in frames)
        {
            if (!PresentMonGameCapture.IsApplicationFrame(sample.Frame) || sample.Frame.PresentIntervalMs is not double ms ||
                !PresentMonGameCapture.ValidInterval(ms))
                continue;
            long previousFrame = sample.Qpc - (long)(ms * (Stopwatch.Frequency / 1000.0));
            if (hasWindowTransition(previousFrame, sample.Qpc)) continue;

            int bucket = (int)Math.Round(Math.Log(ms) / BucketStep);
            var previous = _histogram.GetValueOrDefault(bucket);
            _histogram[bucket] = (previous.Count + 1, previous.Milliseconds + ms);
            count++;
            time += ms;
            _maxMs = Math.Max(_maxMs, ms);
        }
        _frames += count;
        _milliseconds += time;
        if (count == 0) return;

        double fps = 1000 * count / time;
        _minimum = Math.Min(_minimum ?? fps, fps);
        _maximum = Math.Max(_maximum ?? fps, fps);
    }

    public GameSessionFps Snapshot() => new(_frames, _frames > 0 ? 1000 * _frames / _milliseconds : null,
        _minimum, _maximum, Low(100), Low(1000), Percentile(.5), Percentile(.95), Percentile(.99), Percentile(.999),
        _frames > 0 ? _maxMs : null, _milliseconds);

    private double? Percentile(double percentile)
    {
        if (_frames == 0) return null;
        long rank = (long)Math.Ceiling(_frames * percentile);
        foreach (var (_, bucket) in _histogram)
        {
            rank -= bucket.Count;
            if (rank <= 0) return bucket.Milliseconds / bucket.Count;
        }
        return _maxMs;
    }

    private double? Low(int divisor)
    {
        if (_frames < divisor) return null;
        long needed = (_frames + divisor - 1) / divisor;
        long remaining = needed;
        double elapsed = 0;
        foreach (var (_, bucket) in _histogram.Reverse())
        {
            long count = Math.Min(remaining, bucket.Count);
            elapsed += bucket.Milliseconds / bucket.Count * count;
            remaining -= count;
            if (remaining == 0) break;
        }
        return 1000 * needed / elapsed;
    }
}
