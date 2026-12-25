using System.Buffers.Binary;
using System.IO;
using NAudio.Wave;
using SharpAvi.Output;

namespace Master.Services;

internal enum RecorderAudioSource { Desktop, Microphone, Application }

internal sealed record RecorderAudioOptions(bool Loopback, string? MicrophoneId, bool Separate, bool Embed, uint? ApplicationPid)
{
    internal IEnumerable<RecorderAudioSource> Sources()
    {
        if (!Separate && !Embed) yield break;
        if (Loopback) yield return RecorderAudioSource.Desktop;
        if (MicrophoneId != null) yield return RecorderAudioSource.Microphone;
        if (ApplicationPid.HasValue) yield return RecorderAudioSource.Application;
    }

    internal IEnumerable<string> OutputFiles(string videoPath) =>
        Separate ? Sources().Select(source => WavePath(videoPath, source)).Prepend(videoPath) : [videoPath];

    internal static string WavePath(string videoPath, RecorderAudioSource source) => Path.Combine(
        Path.GetDirectoryName(videoPath) ?? "", Path.GetFileNameWithoutExtension(videoPath) + (source switch
        {
            RecorderAudioSource.Desktop => " (PC).wav",
            RecorderAudioSource.Microphone => " (Microfone).wav",
            _ => " (Aplicativo).wav"
        }));
}

internal sealed class RecorderAudioOutput : IDisposable
{
    private const int Samples = RecorderClock.SamplesPerVideoFrame;
    private readonly RecorderClock _clock;
    private readonly IAviAudioStream? _embedded;
    private readonly TrackOutput[] _tracks;
    private readonly byte[] _mixed = new byte[Samples * 4];

    private sealed class TrackOutput(RecorderAudioSource source, RecorderAudioTrack track)
    {
        internal RecorderAudioSource Source { get; } = source;
        internal RecorderAudioTrack Track { get; } = track;
        internal float[] Buffer { get; } = new float[Samples * 2];
        internal byte[] Pcm { get; } = new byte[Samples * track.OutputChannels * 2];
        internal WaveFileWriter? Wave { get; set; }
        internal FileStream? File { get; set; }
    }

    internal RecorderAudioOutput(string path, RecorderAudioOptions options, RecorderClock clock, AviWriter writer,
        (RecorderAudioSource Kind, RecorderAudioTrack Track)[] tracks, IReadOnlySet<string> overwrite)
    {
        _clock = clock;
        _tracks = tracks.Select(item => new TrackOutput(item.Kind, item.Track)).ToArray();
        if (_tracks.Length == 0) return;
        if (options.Embed)
        {
            _embedded = writer.AddAudioStream(2, RecorderClock.SampleRate, 16);
            _embedded.Name = "PR Screen Recorder - Stereo Mix";
        }
        if (!options.Separate) return;
        try
        {
            foreach (var track in _tracks)
            {
                string name = RecorderAudioOptions.WavePath(path, track.Source);
                var stream = new FileStream(name, overwrite.Contains(name) ? FileMode.Create : FileMode.CreateNew, FileAccess.Write, FileShare.Read);
                try
                {
                    track.Wave = new WaveFileWriter(stream, new WaveFormat(RecorderClock.SampleRate, 16, track.Track.OutputChannels),
                        new WaveFileWriterOptions { EnableRf64 = true });
                    track.File = stream;
                }
                catch { stream.Dispose(); throw; }
            }
        }
        catch { Dispose(); throw; }
    }

    internal int WriteBlock(long frame, long wall)
    {
        var slices = _clock.Slices(frame * Samples, Samples, wall);
        foreach (var track in _tracks)
        {
            Array.Clear(track.Buffer);
            foreach (var slice in slices)
            {
                if (slice.MicMuted && track.Source == RecorderAudioSource.Microphone) continue;
                track.Track.Read(slice.Wall, track.Buffer.AsSpan(slice.Offset * 2, slice.Count * 2));
            }
            if (track.Wave == null) continue;
            int channels = track.Track.OutputChannels;
            for (int i = 0; i < Samples; i++)
            for (int channel = 0; channel < channels; channel++)
                BinaryPrimitives.WriteInt16LittleEndian(track.Pcm.AsSpan((i * channels + channel) * 2),
                    ToPcm(track.Buffer[i * 2 + channel]));
            track.Wave.Write(track.Pcm, 0, track.Pcm.Length);
        }

        float peak = 0;
        if (_embedded == null)
        {
            foreach (var track in _tracks)
                foreach (float sample in track.Buffer) peak = Math.Max(peak, Math.Abs(sample));
        }
        else
        {
            foreach (var slice in slices)
            {
                int sources = _tracks.Count(track => !slice.MicMuted || track.Source != RecorderAudioSource.Microphone);
                if (sources == 0) continue;
                int end = (slice.Offset + slice.Count) * 2;
                for (int i = slice.Offset * 2; i < end; i++)
                {
                    float sample = 0;
                    foreach (var track in _tracks) sample += track.Buffer[i];
                    sample /= sources;
                    BinaryPrimitives.WriteInt16LittleEndian(_mixed.AsSpan(i * 2), ToPcm(sample));
                    peak = Math.Max(peak, Math.Abs(sample));
                }
            }
            _embedded.WriteBlock(_mixed, 0, _mixed.Length);
            Array.Clear(_mixed);
        }
        return (int)(Math.Min(1, peak) * 100);
    }

    private static short ToPcm(float sample) => (short)Math.Clamp(MathF.Round(sample * 32768), short.MinValue, short.MaxValue);

    public void Dispose()
    {
        Exception? failure = null;
        foreach (var track in _tracks)
        {
            try
            {
                try { track.Wave?.Dispose(); }
                finally { track.File?.Dispose(); }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { failure ??= ex; }
            finally { track.Wave = null; track.File = null; }
        }
        if (failure != null) throw new IOException("Falha ao finalizar a faixa WAV.", failure);
    }
}
