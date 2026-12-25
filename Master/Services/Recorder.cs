using System.Collections.Concurrent;
using System.Diagnostics;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using SharpAvi.Codecs;
using SharpAvi.Output;

namespace Master.Services;

internal sealed class Recorder : IDisposable
{
    private readonly AviWriter writer;
    private readonly IAviVideoStream videoStream;
    private readonly MJpegWpfVideoEncoder? _encoder;
    private readonly RecorderAudioOutput _audioOutput;
    private readonly CaptureSource[] _sources;
    private readonly ConcurrentQueue<string> _audioWarnings = new();
    private readonly RecorderClock _clock = new();
    private readonly ManualResetEvent stopThread = new(false);
    private readonly Thread screenThread;
    private readonly int _audioGraceSamples;
    private int _disposed;
    private Exception? _failure;
    private long _stopWall;

    private readonly int x, y, width, height;
    private readonly bool captureCursor;
    private readonly IntPtr targetWindowHandle;

    internal bool Mute { get => _clock.Muted; set => _clock.Mute(RecorderClock.Now, value); }
    internal bool IsPaused => _clock.Paused;
    internal Exception? Failure => Volatile.Read(ref _failure);
    internal string[] AudioWarnings => _audioWarnings.ToArray();
    internal bool WritesSeparateAudio { get; }
    internal void Pause() => _clock.Pause(RecorderClock.Now);
    internal void Resume() => _clock.Resume(RecorderClock.Now);

    internal static Task<Recorder> CreateAsync(string filePath, int quality, int x, int y, int width, int height,
        bool captureCursor, RecorderAudioOptions audio, IntPtr targetWindowHandle, IReadOnlySet<string> overwrite) => Task.Run(async () =>
    {
        var sources = new List<CaptureSource>();
        try
        {
            foreach (var kind in audio.Sources())
                sources.Add(await CaptureSource.OpenAsync(kind, audio).ConfigureAwait(false));
            foreach (var source in sources) source.Recorder.StartRecording();
            long deadline = Environment.TickCount64 + 2000;
            while (sources.Any(source => source.Recorder.CaptureState == CaptureState.Starting) && Environment.TickCount64 < deadline)
                await Task.Delay(10).ConfigureAwait(false);
            foreach (var source in sources)
            {
                if (source.Recorder.CaptureState != CaptureState.Capturing)
                    throw new InvalidOperationException($"A faixa de {source.Label} não iniciou.", source.Failure);
            }
            return new Recorder(filePath, quality, x, y, width, height, captureCursor, audio, targetWindowHandle,
                overwrite, sources.ToArray());
        }
        catch
        {
            foreach (var source in sources) source.Dispose();
            throw;
        }
    });

    private Recorder(string filePath, int quality, int x, int y, int width, int height, bool captureCursor,
        RecorderAudioOptions audio, IntPtr targetWindowHandle, IReadOnlySet<string> overwrite, CaptureSource[] sources)
    {
        this.x = x;
        this.y = y;
        this.width = width;
        this.height = height;
        this.captureCursor = captureCursor;
        this.targetWindowHandle = targetWindowHandle;
        _sources = sources;
        WritesSeparateAudio = audio.Separate && sources.Length > 0;
        _audioGraceSamples = sources.Length == 0 ? 0 :
            RecorderClock.SampleRate * Math.Clamp(2 * sources.Max(source => source.Recorder.LatencyMilliseconds) + 70, 150, 600) / 1000;
        foreach (var source in sources)
            source.Recorder.RecordingStopped += (_, e) =>
            {
                if (e.Exception != null) _audioWarnings.Enqueue($"{source.Label}: {e.Exception.Message}");
            };

        var file = new FileStream(filePath, overwrite.Contains(filePath) ? FileMode.Create : FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        writer = new AviWriter(file, false) { FramesPerSecond = RecorderClock.VideoFps, EmitIndex1 = true };
        try
        {
            if (quality == 0) videoStream = writer.AddUncompressedVideoStream(width, height);
            else
            {
                _encoder = new MJpegWpfVideoEncoder(width, height, quality);
                videoStream = writer.AddVideoStream(width, height, _encoder.BitsPerPixel);
                videoStream.Codec = _encoder.Codec;
            }
            videoStream.Name = "PR Screen Recorder - Video";
            _audioOutput = new RecorderAudioOutput(filePath, audio, _clock, writer,
                sources.Select(source => (source.Kind, source.Track)).ToArray(), overwrite);
        }
        catch
        {
            try { writer.Close(); }
            finally { file.Dispose(); stopThread.Dispose(); }
            throw;
        }

        screenThread = new Thread(RecordScreen) { Name = "PR Screen Recorder", IsBackground = true };
        screenThread.SetApartmentState(ApartmentState.STA);
        screenThread.Start();
    }

    private void RecordScreen()
    {
        const int block = RecorderClock.SamplesPerVideoFrame;
        long videoFrames = 0, audioFrames = 0, repeated = 0;
        try
        {
            var incoming = new byte[checked(width * height * 4)];
            var last = new byte[_encoder?.MaxEncodedSize ?? incoming.Length];
            int lastLength = 0;
            while (_clock.Paused && !stopThread.WaitOne(5)) { }
            if (stopThread.WaitOne(0)) return;
            Screenshot(incoming);
            long firstFrameAt = RecorderClock.Now;
            _clock.Start(firstFrameAt);
            if (stopThread.WaitOne(0)) return;
            SaveFresh();
            while (!stopThread.WaitOne(0))
            {
                long now = RecorderClock.Now;
                WriteAvailableAudio(now, finishing: false);
                if (!_clock.Paused && _clock.Elapsed(now) / block >= videoFrames)
                {
                    Screenshot(incoming);
                    long captured = RecorderClock.Now;
                    if (!stopThread.WaitOne(0) && !_clock.Paused)
                    {
                        RepeatTo(_clock.Elapsed(captured) / block);
                        SaveFresh();
                    }
                }
                else stopThread.WaitOne(5);
            }

            long finalTime = RecorderClock.Now;
            long total = (_clock.Elapsed(finalTime) + block - 1) / block;
            RepeatTo(total);
            if (_sources.Length > 0)
            {
                long wait = _audioGraceSamples - (RecorderClock.Now - Volatile.Read(ref _stopWall));
                if (wait > 0) Thread.Sleep(TimeSpan.FromSeconds(wait / (double)RecorderClock.SampleRate));
                WriteAvailableAudio(RecorderClock.Now, finishing: true);
            }

            void SaveFresh()
            {
                if (_encoder != null) lastLength = _encoder.EncodeFrame(incoming, 0, last, 0, out _);
                else
                {
                    (incoming, last) = (last, incoming);
                    lastLength = last.Length;
                }
                videoStream.WriteFrame(true, last, 0, lastLength);
                videoFrames++;
            }

            void RepeatTo(long target)
            {
                while (lastLength > 0 && videoFrames < target)
                {
                    videoStream.WriteFrame(true, last, 0, lastLength);
                    videoFrames++;
                    repeated++;
                }
            }

            void WriteAvailableAudio(long wall, bool finishing)
            {
                if (_sources.Length == 0) return;
                long ready = finishing ? videoFrames : Math.Min(videoFrames, _clock.Elapsed(wall - _audioGraceSamples) / block);
                while (audioFrames < ready)
                {
                    int peak = _audioOutput.WriteBlock(audioFrames, wall);
                    audioFrames++;
                    OnPeakVolumeChanged?.Invoke(this, new OnPeakVolumeChangedArgs { Volume = peak });
                }
            }
        }
        catch (Exception ex)
        {
            Volatile.Write(ref _failure, ex);
            Debug.WriteLine($"Gravador de tela: {ex}");
        }
        finally
        {
            Debug.WriteLine($"Gravador de tela: {videoFrames} quadros ({repeated} repetidos), {audioFrames} blocos de áudio.");
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        long stop = RecorderClock.Now;
        Volatile.Write(ref _stopWall, stop);
        _clock.Stop(stop);
        stopThread.Set();
        screenThread.Join();
        try
        {
            foreach (var source in _sources)
            {
                source.Dispose();
                Debug.WriteLine($"Gravador de tela ({source.Label}): {source.Track.Discontinuities} descontinuidades, " +
                    $"{source.Track.TimestampFallbacks} pacotes sem timestamp WASAPI válido.");
            }
            _audioOutput.Dispose();
        }
        finally
        {
            try { writer.Close(); }
            finally { stopThread.Dispose(); }
        }
    }

    private sealed class CaptureSource : IDisposable
    {
        internal RecorderAudioSource Kind { get; }
        internal WasapiRecorder Recorder { get; }
        internal RecorderAudioTrack Track { get; }
        internal Exception? Failure { get; private set; }
        internal string Label => Kind switch
        {
            RecorderAudioSource.Desktop => "áudio do PC",
            RecorderAudioSource.Microphone => "microfone",
            _ => "áudio do aplicativo"
        };

        private CaptureSource(RecorderAudioSource kind, WasapiRecorder recorder)
        {
            Kind = kind;
            Recorder = recorder;
            Track = new RecorderAudioTrack(recorder.WaveFormat);
            recorder.DataAvailable += Track.Capture;
            recorder.RecordingStopped += (_, e) => Failure = e.Exception;
        }

        internal static async Task<CaptureSource> OpenAsync(RecorderAudioSource kind, RecorderAudioOptions options)
        {
            var builder = new WasapiRecorderBuilder().WithBufferLength(30).WithEventSync().WithMmcssThreadPriority("Audio");
            WasapiRecorder recorder;
            if (kind == RecorderAudioSource.Microphone)
            {
                using var devices = new MMDeviceEnumerator();
                using var mic = devices.GetDevice(options.MicrophoneId!);
                recorder = builder.WithDevice(mic).Build();
            }
            else if (options.ApplicationPid is uint pid)
            {
                if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 20348))
                    throw new PlatformNotSupportedException("A faixa por aplicativo requer Windows com suporte à captura WASAPI por processo.");
                var mode = kind == RecorderAudioSource.Application
                    ? ProcessLoopbackMode.IncludeTargetProcessTree : ProcessLoopbackMode.ExcludeTargetProcessTree;
                recorder = await builder.WithProcessLoopback(pid, mode)
                    .WithFormat(WaveFormat.CreateIeeeFloatWaveFormat(RecorderClock.SampleRate, 2)).BuildAsync().ConfigureAwait(false);
            }
            else recorder = builder.WithLoopbackCapture().Build();
            try { return new CaptureSource(kind, recorder); }
            catch { recorder.Dispose(); throw; }
        }

        public void Dispose()
        {
            Recorder.DataAvailable -= Track.Capture;
            try { Recorder.Dispose(); }
            catch (Exception ex) { Debug.WriteLine($"Gravador de tela ({Label}): {ex}"); }
        }
    }

    internal event EventHandler<OnPeakVolumeChangedArgs>? OnPeakVolumeChanged;


    [StructLayout(LayoutKind.Sequential)]
    public struct POINTAPI
    {
        public int x;
        public int y;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct CURSORINFO
    {
        public int cbSize;
        public int flags;
        public IntPtr hCursor;
        public POINTAPI ptScreenPos;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
        public int Width => Right - Left;
        public int Height => Bottom - Top;
    }

    [DllImport("user32.dll")]
    public static extern bool GetCursorInfo(out CURSORINFO pci);

    [DllImport("user32.dll")]
    public static extern bool DrawIcon(IntPtr hDC, int X, int Y, IntPtr hIcon);

    [DllImport("user32.dll")]
    public static extern bool IsWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    public static extern bool PrintWindow(IntPtr hwnd, IntPtr hdcBlt, uint nFlags);

    [DllImport("dwmapi.dll")]
    public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);

    public const int CURSOR_SHOWING = 0x00000001;
    public const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;

    private void Screenshot(byte[] buffer)
    {
        using var bmp = new Bitmap(width, height);
        using var g = Graphics.FromImage(bmp);

        // Caso seja captura específica de uma janela/jogo (Estilo OBS Studio)
        if (targetWindowHandle != IntPtr.Zero && IsWindow(targetWindowHandle))
        {
            RECT winRect;
            if (DwmGetWindowAttribute(targetWindowHandle, DWMWA_EXTENDED_FRAME_BOUNDS, out winRect, Marshal.SizeOf(typeof(RECT))) != 0)
            {
                GetWindowRect(targetWindowHandle, out winRect);
            }

            int srcW = Math.Max(1, winRect.Width);
            int srcH = Math.Max(1, winRect.Height);

            // Se o tamanho da janela for exatamente a resolução do vídeo gravado
            if (srcW == width && srcH == height)
            {
                g.CopyFromScreen(winRect.Left, winRect.Top, 0, 0, new Size(width, height), CopyPixelOperation.SourceCopy);
            }
            else
            {
                // Escala suavemente para a resolução de saída definida pelo usuário (ex: 1080p, 2K, 4K)
                using var rawBmp = new Bitmap(srcW, srcH);
                using (var gRaw = Graphics.FromImage(rawBmp))
                {
                    gRaw.CopyFromScreen(winRect.Left, winRect.Top, 0, 0, new Size(srcW, srcH), CopyPixelOperation.SourceCopy);
                }
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.Bilinear;
                g.DrawImage(rawBmp, 0, 0, width, height);
            }

            if (captureCursor)
            {
                CURSORINFO pci;
                pci.cbSize = Marshal.SizeOf(typeof(CURSORINFO));
                if (GetCursorInfo(out pci) && pci.flags == CURSOR_SHOWING)
                {
                    double scaleX = (double)width / srcW;
                    double scaleY = (double)height / srcH;
                    int relX = (int)((pci.ptScreenPos.x - winRect.Left) * scaleX);
                    int relY = (int)((pci.ptScreenPos.y - winRect.Top) * scaleY);
                    if (relX >= 0 && relX < width && relY >= 0 && relY < height)
                    {
                        DrawIcon(g.GetHdc(), relX, relY, pci.hCursor);
                        g.ReleaseHdc();
                    }
                }
            }
        }
        else
        {
            // Captura padrão de tela ou região da área de trabalho
            g.CopyFromScreen(new Point(x, y), Point.Empty, new Size(width, height), CopyPixelOperation.SourceCopy);

            if (captureCursor)
            {
                CURSORINFO pci;
                pci.cbSize = Marshal.SizeOf(typeof(CURSORINFO));
                if (GetCursorInfo(out pci) && pci.flags == CURSOR_SHOWING)
                {
                    int relX = pci.ptScreenPos.x - x;
                    int relY = pci.ptScreenPos.y - y;
                    if (relX >= 0 && relX < width && relY >= 0 && relY < height)
                    {
                        DrawIcon(g.GetHdc(), relX, relY, pci.hCursor);
                        g.ReleaseHdc();
                    }
                }
            }
        }

        g.Flush();

        var bits = bmp.LockBits(
            new Rectangle(0, 0, width, height),
            ImageLockMode.ReadOnly,
            PixelFormat.Format32bppRgb
        );
        Marshal.Copy(bits.Scan0, buffer, 0, buffer.Length);
        bmp.UnlockBits(bits);
    }
}

internal sealed class OnPeakVolumeChangedArgs : EventArgs
{
    public int Volume { get; init; }
}
