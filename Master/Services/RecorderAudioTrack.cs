using System.Buffers.Binary;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace Master.Services;

internal sealed class RecorderAudioTrack
{
    private const int Rate = RecorderClock.SampleRate;
    private const int Phases = 128, Taps = 16;
    private readonly WaveFormat _format;
    private readonly int _bytesPerChannel;
    private readonly bool _float;
    private readonly double _ratio;
    private readonly (float Left, float Right)[] _channels;
    private readonly float[,]? _kernel;
    private readonly object _gate = new();
    private readonly LinkedList<Packet> _packets = new();
    private long _lastDeviceEnd;
    private double _lastEnd;
    private bool _hasAnchor, _timestampTrusted;
    private long _gaps, _timestampFallbacks;

    private sealed record Packet(double Start, double End, long DevicePosition, float[] Stereo)
    {
        public int Frames => Stereo.Length / 2;
    }

    internal RecorderAudioTrack(WaveFormat format)
    {
        _format = format;
        var standard = format is WaveFormatExtensible ext ? ext.ToStandardWaveFormat() : format;
        _float = standard.Encoding == WaveFormatEncoding.IeeeFloat;
        _bytesPerChannel = format.BitsPerSample / 8;
        if (format.SampleRate <= 0 || format.Channels <= 0 || format.BlockAlign < _bytesPerChannel * format.Channels ||
            (_float ? format.BitsPerSample is not (32 or 64) :
             standard.Encoding != WaveFormatEncoding.Pcm || format.BitsPerSample is not (8 or 16 or 24 or 32)))
            throw new NotSupportedException($"Formato de áudio incompatível: {format}.");
        _ratio = format.SampleRate / (double)Rate;
        _channels = ChannelWeights(format.Channels, (format as WaveFormatExtensible)?.ChannelMask ?? 0);
        if (format.SampleRate != Rate) _kernel = ResamplingKernel(_ratio);
    }

    internal int OutputChannels => _format.Channels == 1 ? 1 : 2;
    internal long Discontinuities => Interlocked.Read(ref _gaps);
    internal long TimestampFallbacks => Interlocked.Read(ref _timestampFallbacks);

    internal void Capture(ReadOnlySpan<byte> data, AudioClientBufferFlags flags, long devicePosition, long qpc)
    {
        int frames = data.Length / _format.BlockAlign;
        if (frames <= 0) return;
        bool validTime = qpc > 0 && (flags & AudioClientBufferFlags.TimestampError) == 0;
        if (!validTime) Interlocked.Increment(ref _timestampFallbacks);
        bool discontinuity = (flags & AudioClientBufferFlags.DataDiscontinuity) != 0;
        if (discontinuity) Interlocked.Increment(ref _gaps);
        double packetTime = validTime ? RecorderClock.PacketTime(qpc) : RecorderClock.Now - frames / _ratio;
        float[] stereo = new float[frames * 2];
        if ((flags & AudioClientBufferFlags.Silent) == 0) Decode(data, stereo);
        lock (_gate)
        {
            bool consecutive = _hasAnchor && !discontinuity &&
                (!validTime || _timestampTrusted && devicePosition == _lastDeviceEnd && Math.Abs(packetTime - _lastEnd) < Rate * .04);
            double start = consecutive ? _lastEnd : packetTime;
            double duration = frames / _ratio;
            // Correct small differences between the device clock and QPC without inserting or removing a packet.
            if (consecutive && validTime && Math.Abs(packetTime - start) > .5)
            {
                double adjustment = Math.Clamp((packetTime - start) * .04, -duration * .002, duration * .002);
                duration += adjustment;
            }
            if (!consecutive && _kernel == null) start = Math.Round(start);
            if (validTime || !consecutive) _timestampTrusted = validTime;
            _hasAnchor = true;
            _lastDeviceEnd = devicePosition + frames;
            _lastEnd = start + duration;
            if (_packets.Last is { } last && start < last.Value.Start)
            {
                if (_lastEnd <= last.Value.End) return;
                _packets.RemoveLast();
            }
            _packets.AddLast(new Packet(start, _lastEnd, devicePosition, stereo));
            while (_packets.First is { } oldest && oldest.Value.End < _lastEnd - 12 * Rate)
                _packets.RemoveFirst();
        }
    }

    internal void Read(long wall, Span<float> output)
    {
        int count = output.Length / 2;
        if (count == 0) return;
        output.Clear();
        lock (_gate)
        {
            while (_packets.First?.Next is { } next && next.Value.End <= wall - 1)
                _packets.RemoveFirst();
            var node = _packets.First;
            for (int f = 0; f < count && node != null; f++)
            {
                double at = wall + f;
                while (node != null && node.Value.End <= at) node = node.Next;
                if (node == null || at < node.Value.Start) continue;
                double index = (at - node.Value.Start) * node.Value.Frames / (node.Value.End - node.Value.Start);
                int whole = Math.Min((int)index, node.Value.Frames - 1);
                if (_kernel == null)
                {
                    var packet = node.Value;
                    float fraction = (float)(index - whole);
                    var following = packet;
                    int nextFrame = whole + 1;
                    if (nextFrame == packet.Frames)
                    {
                        if (node.Next is { } after && Contiguous(packet, after.Value)) { following = after.Value; nextFrame = 0; }
                        else nextFrame = whole;
                    }
                    for (int channel = 0; channel < 2; channel++)
                    {
                        float sample = packet.Stereo[whole * 2 + channel];
                        output[f * 2 + channel] = sample + (following.Stereo[nextFrame * 2 + channel] - sample) * fraction;
                    }
                    continue;
                }
                int phase = Math.Min(Phases - 1, (int)((index - whole) * Phases));
                float left = 0, right = 0;
                for (int tap = 0; tap < Taps; tap++)
                {
                    int sample = whole + tap - (Taps / 2 - 1);
                    var packet = node.Value;
                    if (sample < 0 && node.Previous is { } previous && Contiguous(previous.Value, packet))
                    {
                        packet = previous.Value;
                        sample += packet.Frames;
                    }
                    else if (sample >= packet.Frames && node.Next is { } following && Contiguous(packet, following.Value))
                    {
                        sample -= packet.Frames;
                        packet = following.Value;
                    }
                    sample = Math.Clamp(sample, 0, packet.Frames - 1);
                    left += packet.Stereo[sample * 2] * _kernel[phase, tap];
                    right += packet.Stereo[sample * 2 + 1] * _kernel[phase, tap];
                }
                output[f * 2] = Math.Clamp(left, -1, 1);
                output[f * 2 + 1] = Math.Clamp(right, -1, 1);
            }
        }
    }

    private static bool Contiguous(Packet a, Packet b) =>
        a.DevicePosition + a.Frames == b.DevicePosition && Math.Abs(a.End - b.Start) < 1;

    private void Decode(ReadOnlySpan<byte> data, Span<float> stereo)
    {
        for (int frame = 0; frame < stereo.Length / 2; frame++)
        for (int channel = 0; channel < _channels.Length; channel++)
        {
            int offset = frame * _format.BlockAlign + channel * _bytesPerChannel;
            var sample = data.Slice(offset, _bytesPerChannel);
            float value = _float
                ? _bytesPerChannel == 4 ? BinaryPrimitives.ReadSingleLittleEndian(sample) : (float)BinaryPrimitives.ReadDoubleLittleEndian(sample)
                : _bytesPerChannel switch
                {
                    1 => (sample[0] - 128) / 128f,
                    2 => BinaryPrimitives.ReadInt16LittleEndian(sample) / 32768f,
                    3 => (sample[0] | sample[1] << 8 | (sbyte)sample[2] << 16) / 8388608f,
                    _ => BinaryPrimitives.ReadInt32LittleEndian(sample) / 2147483648f
                };
            if (float.IsFinite(value))
            {
                value = Math.Clamp(value, -1, 1);
                stereo[frame * 2] += value * _channels[channel].Left;
                stereo[frame * 2 + 1] += value * _channels[channel].Right;
            }
        }
    }

    private static (float Left, float Right)[] ChannelWeights(int channels, int mask)
    {
        if (channels == 1) return [(1, 1)];
        if (channels == 2) return [(1, 0), (0, 1)];
        if (mask == 0) mask = channels switch { 4 => 0x33, 6 => 0x3F, 8 => 0x63F, _ => (1 << Math.Min(18, channels)) - 1 };
        var weights = Enumerable.Range(0, 18).Where(bit => (mask & (1 << bit)) != 0)
            .Select(bit => bit switch
            {
                0 => (1f, 0f), 1 => (0f, 1f), 3 => (0f, 0f),
                4 or 6 or 9 or 12 or 15 => (.707f, 0f),
                5 or 7 or 10 or 14 or 17 => (0f, .707f),
                _ => (.707f, .707f)
            }).Take(channels).ToArray();
        Array.Resize(ref weights, channels);
        float left = Math.Max(1, weights.Sum(w => w.Item1)), right = Math.Max(1, weights.Sum(w => w.Item2));
        return weights.Select(w => (w.Item1 / left, w.Item2 / right)).ToArray();
    }

    private static float[,] ResamplingKernel(double ratio)
    {
        var result = new float[Phases, Taps];
        double cutoff = Math.Min(1, 1 / ratio) * .94;
        for (int phase = 0; phase < Phases; phase++)
        {
            double sum = 0;
            for (int tap = 0; tap < Taps; tap++)
            {
                double x = tap - (Taps / 2 - 1) - phase / (double)Phases;
                double sinc = Math.Abs(x) < 1e-8 ? cutoff : Math.Sin(Math.PI * cutoff * x) / (Math.PI * x);
                double window = .5 + .5 * Math.Cos(Math.PI * x / (Taps / 2));
                result[phase, tap] = (float)(sinc * window);
                sum += result[phase, tap];
            }
            for (int tap = 0; tap < Taps; tap++) result[phase, tap] /= (float)sum;
        }
        return result;
    }
}
