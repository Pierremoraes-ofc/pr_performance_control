using System.Buffers.Binary;
using System.Diagnostics;
using NAudio.Dsp;
using NAudio.Wave;

namespace Master.Services;

internal readonly record struct AudioWaveBand(float Level, float Background, float Reference)
{
    public float AboveGate(float gate, float contrast)
    {
        if (Level < 0.0015f) return 0;
        float threshold = Math.Max(Reference * gate, Background * contrast);
        return Math.Max(0, Level - threshold) / Reference;
    }
}

internal readonly record struct AudioWaveLevel(float Full, AudioWaveBand Bass, AudioWaveBand Mid, AudioWaveBand Treble, float Fade = 1)
{
    public float Height(float bassGain, float midGain, float trebleGain, float gate, float contrast)
    {
        float bass = Bass.AboveGate(gate, contrast) * bassGain;
        float mid = Mid.AboveGate(gate, contrast) * midGain;
        float treble = Treble.AboveGate(gate, contrast) * trebleGain;
        float strength = MathF.Sqrt(bass * bass + mid * mid + treble * treble);
        return (1 - MathF.Exp(-2.7f * strength)) * Fade;
    }

    public static float Compress(float rms) => Math.Clamp(MathF.Sqrt(rms) * 1.45f, 0, 1);
}

internal sealed class MediaAudioWave : IDisposable
{
    internal const int Capacity = 96;
    private static readonly Guid FloatFormat = new("00000003-0000-0010-8000-00aa00389b71");
    private readonly object _gate = new();
    private readonly AudioWaveLevel[] _levels = new AudioWaveLevel[Capacity];
    private WasapiRecorder? _capture;
    private ChannelBands[] _channels = [];
    private int _next, _frameCount, _sampleRate;
    private long _received, _retryAt;
    private double _energy, _bassEnergy, _midEnergy, _trebleEnergy;
    private float _reference;
    private BandEnvelope _bass, _mid, _treble;
    private volatile bool _ended;

    public void SetActive(bool active)
    {
        if (!active) { Stop(); _retryAt = 0; return; }
        if (_ended) Stop();
        if (_capture != null || Environment.TickCount64 < _retryAt) return;
        _retryAt = Environment.TickCount64 + 3000;
        try
        {
            var capture = new WasapiRecorderBuilder().WithLoopbackCapture().Build();
            _capture = capture;
            capture.DataAvailable += (buffer, _, _, _) => Accept(buffer, capture.WaveFormat, capture);
            capture.RecordingStopped += (_, _) =>
            {
                if (ReferenceEquals(Volatile.Read(ref _capture), capture)) _ended = true;
            };
            capture.StartRecording();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Media audio] {ex.Message}");
            Stop();
        }
    }

    public AudioWaveLevel[] ReadLevels()
    {
        lock (_gate)
        {
            long silence = Environment.TickCount64 - _received;
            if (_received == 0 || silence >= 450 || !_levels.Any(level => level.Full > 0.00001f)) return [];
            var waveform = new AudioWaveLevel[Capacity];
            float decay = silence <= 100 ? 1 : Math.Clamp(1 - (silence - 100) / 350f, 0, 1);
            for (int i = 0; i < waveform.Length; i++)
            {
                var level = _levels[(_next + i) % Capacity];
                waveform[i] = level with { Full = level.Full * decay * decay, Fade = decay };
            }
            return waveform;
        }
    }

    internal void Accept(ReadOnlySpan<byte> bytes, WaveFormat format, WasapiRecorder? source = null)
    {
        int channels = format.Channels, sampleBytes = format.BitsPerSample / 8, block = format.BlockAlign;
        if (channels <= 0 || format.SampleRate < 1000 || block < channels * sampleBytes || sampleBytes is < 2 or > 4) return;
        int window = Math.Max(1, format.SampleRate / 85);
        bool isFloat = format.Encoding == WaveFormatEncoding.IeeeFloat || format is WaveFormatExtensible ext && ext.SubFormat == FloatFormat;
        lock (_gate)
        {
            if (source != null && !ReferenceEquals(_capture, source)) return;
            if (_sampleRate != format.SampleRate || _channels.Length != channels)
            {
                ClearLevels();
                _sampleRate = format.SampleRate;
                _channels = Enumerable.Range(0, channels).Select(_ => new ChannelBands(_sampleRate)).ToArray();
            }
            for (int i = 0; i + block <= bytes.Length; i += block)
            {
                for (int channel = 0; channel < channels; channel++)
                {
                    var sample = bytes.Slice(i + channel * sampleBytes, sampleBytes);
                    float value = sampleBytes switch
                    {
                        4 when isFloat => BinaryPrimitives.ReadSingleLittleEndian(sample),
                        4 => BinaryPrimitives.ReadInt32LittleEndian(sample) / 2147483648f,
                        3 => (sample[0] << 8 | sample[1] << 16 | sample[2] << 24) / 2147483648f,
                        _ => BinaryPrimitives.ReadInt16LittleEndian(sample) / 32768f
                    };
                    if (!float.IsFinite(value)) continue;
                    value = Math.Clamp(value, -1, 1);
                    _channels[channel].Measure(value, out float bass, out float mid, out float treble);
                    _energy += value * value;
                    _bassEnergy += bass * bass;
                    _midEnergy += mid * mid;
                    _trebleEnergy += treble * treble;
                }
                if (++_frameCount < window) continue;
                int samples = _frameCount * channels;
                float full = Rms(_energy);
                _reference = TrackPeak(_reference, full);
                // Keep faint bands from being stretched to full height when another band dominates.
                float minimumReference = Math.Max(0.008f, _reference * 0.32f);
                _levels[_next] = new AudioWaveLevel(full,
                    _bass.Measure(Rms(_bassEnergy), minimumReference),
                    _mid.Measure(Rms(_midEnergy), minimumReference),
                    _treble.Measure(Rms(_trebleEnergy), minimumReference));
                _next = (_next + 1) % Capacity;
                _received = Environment.TickCount64;
                _energy = _bassEnergy = _midEnergy = _trebleEnergy = 0;
                _frameCount = 0;

                float Rms(double energy) => (float)Math.Sqrt(energy / samples);
            }
        }
    }

    private void Stop()
    {
        WasapiRecorder? capture;
        lock (_gate)
        {
            capture = _capture;
            _capture = null;
            _channels = [];
            ClearLevels();
        }
        capture?.Dispose();
        _ended = false;
    }

    private void ClearLevels()
    {
        Array.Clear(_levels);
        _frameCount = _next = 0;
        _energy = _bassEnergy = _midEnergy = _trebleEnergy = 0;
        _reference = 0;
        _bass = _mid = _treble = default;
        _received = 0;
    }

    private static float TrackPeak(float peak, float level) => Math.Max(level, peak * 0.992f);

    private struct BandEnvelope
    {
        private float _peak, _background;

        public AudioWaveBand Measure(float level, float minimumReference)
        {
            _peak = TrackPeak(_peak, level);
            var band = new AudioWaveBand(level, _background, Math.Max(_peak, minimumReference));
            _background += (level - _background) * (level > _background ? 0.14f : 0.055f);
            return band;
        }
    }

    private sealed class ChannelBands(int sampleRate)
    {
        private const float Q = 0.7071068f;
        private const float BassCutoff = 250;
        private readonly BiQuadFilter _bass = BiQuadFilter.LowPassFilter(sampleRate, BassCutoff, Q);
        private readonly BiQuadFilter _bassSlope = BiQuadFilter.LowPassFilter(sampleRate, BassCutoff, Q);
        private readonly BiQuadFilter _midLow = BiQuadFilter.HighPassFilter(sampleRate, BassCutoff, Q);
        private readonly BiQuadFilter _midHigh = BiQuadFilter.LowPassFilter(sampleRate, TrebleCutoff(sampleRate), Q);
        private readonly BiQuadFilter _treble = BiQuadFilter.HighPassFilter(sampleRate, TrebleCutoff(sampleRate), Q);
        private readonly BiQuadFilter _trebleSlope = BiQuadFilter.HighPassFilter(sampleRate, TrebleCutoff(sampleRate), Q);

        private static float TrebleCutoff(int rate) => Math.Min(4000, rate * 0.45f);

        public void Measure(float sample, out float bass, out float mid, out float treble)
        {
            bass = _bassSlope.Transform(_bass.Transform(sample));
            mid = _midHigh.Transform(_midLow.Transform(sample));
            treble = _trebleSlope.Transform(_treble.Transform(sample));
        }
    }

    public void Dispose() => Stop();
}
