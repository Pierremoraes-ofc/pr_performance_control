using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using NAudio.Wave;
using SharpAvi.Codecs;
using SharpAvi.Output;

namespace Master.Services
{
    public class Recorder : IDisposable
    {
        private readonly AviWriter writer;
        private readonly IAviVideoStream videoStream;
        private readonly IAviAudioStream? audioStream;

        private WasapiLoopbackCapture? _loopbackCapture;
        private WaveInEvent? _micCapture;

        private WaveFileWriter? _waveFileLoopback;
        private WaveFileWriter? _waveFileMic;

        private readonly ConcurrentQueue<short> _loopbackQueue = new();
        private readonly ConcurrentQueue<short> _micQueue = new();

        private readonly Thread screenThread;
        private readonly ManualResetEvent stopThread = new(false);

        private readonly int x;
        private readonly int y;
        private readonly int width;
        private readonly int height;
        private readonly bool captureCursor;
        private readonly IntPtr targetWindowHandle;

        private const int AUDIO_SAMPLE_RATE = 48000;
        private const int AUDIO_CHANNELS = 2; // Stereo
        private const int AUDIO_BITS = 16;
        private const int MAX_BUFFER_SAMPLES = AUDIO_SAMPLE_RATE * AUDIO_CHANNELS * 2; // 2 sec limit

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

        public bool Mute = false;

        public bool IsPaused { get; private set; } = false;
        private readonly object _pauseLock = new();
        private readonly Stopwatch _pauseStopwatch = new();
        private TimeSpan _totalPausedTime = TimeSpan.Zero;

        public void Pause()
        {
            lock (_pauseLock)
            {
                if (!IsPaused)
                {
                    IsPaused = true;
                    _pauseStopwatch.Restart();
                }
            }
        }

        public void Resume()
        {
            lock (_pauseLock)
            {
                if (IsPaused)
                {
                    _pauseStopwatch.Stop();
                    _totalPausedTime += _pauseStopwatch.Elapsed;
                    IsPaused = false;
                    // Limpar sobras de áudio gravadas durante a pausa
                    _loopbackQueue.Clear();
                    _micQueue.Clear();
                }
            }
        }

        public Recorder(
            string filePath,
            int quality,
            int x, int y, int width, int height,
            bool captureCursor,
            bool enableLoopback,
            int micDeviceIndex,
            bool separateAudio,
            IntPtr targetWindowHandle = default)
        {
            this.x = x;
            this.y = y;
            this.width = width;
            this.height = height;
            this.captureCursor = captureCursor;
            this.targetWindowHandle = targetWindowHandle;

            writer = new AviWriter(filePath)
            {
                FramesPerSecond = 30,
                EmitIndex1 = true,
            };

            if (quality == 0)
            {
                videoStream = writer.AddUncompressedVideoStream(width, height);
                videoStream.Name = "PR Screen Recorder - Video stream";
            }
            else
            {
                videoStream = writer.AddMJpegWpfVideoStream(width, height, quality);
                videoStream.Name = "PR Screen Recorder - Video stream";
            }

            bool hasAudio = enableLoopback || (micDeviceIndex >= 0);

            if (hasAudio)
            {
                audioStream = writer.AddAudioStream(
                    channelCount: AUDIO_CHANNELS,
                    samplesPerSecond: AUDIO_SAMPLE_RATE,
                    bitsPerSample: AUDIO_BITS
                );
                audioStream.Name = "PR Screen Recorder - Master Audio (Mixed)";
            }

            string baseDir = Path.GetDirectoryName(filePath) ?? "";
            string baseName = Path.GetFileNameWithoutExtension(filePath);

            // 1. Inicializar Loopback (Sons do PC / Jogo)
            if (enableLoopback)
            {
                try
                {
                    _loopbackCapture = new WasapiLoopbackCapture();
                    _loopbackCapture.DataAvailable += Loopback_DataAvailable;

                    if (separateAudio)
                    {
                        string loopPath = Path.Combine(baseDir, baseName + " (Game audio).wav");
                        _waveFileLoopback = new WaveFileWriter(loopPath, new WaveFormat(AUDIO_SAMPLE_RATE, 16, AUDIO_CHANNELS));
                    }

                    _loopbackCapture.StartRecording();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("Erro ao iniciar Loopback: " + ex.Message);
                    _loopbackCapture = null;
                }
            }

            // 2. Inicializar Microfone (Voz)
            if (micDeviceIndex >= 0)
            {
                try
                {
                    _micCapture = new WaveInEvent
                    {
                        DeviceNumber = micDeviceIndex,
                        WaveFormat = new WaveFormat(AUDIO_SAMPLE_RATE, 16, 1), // 48kHz mono 16-bit
                        BufferMilliseconds = 25,
                        NumberOfBuffers = 3
                    };
                    _micCapture.DataAvailable += Mic_DataAvailable;

                    if (separateAudio)
                    {
                        string micPath = Path.Combine(baseDir, baseName + " (Mic audio).wav");
                        _waveFileMic = new WaveFileWriter(micPath, _micCapture.WaveFormat);
                    }

                    _micCapture.StartRecording();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("Erro ao iniciar Microfone: " + ex.Message);
                    _micCapture = null;
                }
            }

            screenThread = new Thread(RecordScreen)
            {
                Name = typeof(Recorder).Name + ".RecordScreen",
                IsBackground = true
            };
            screenThread.Start();
        }

        private void Loopback_DataAvailable(object? sender, WaveInEventArgs e)
        {
            if (IsPaused || _loopbackCapture == null) return;

            try
            {
                int inChannels = _loopbackCapture.WaveFormat.Channels;
                int inRate = _loopbackCapture.WaveFormat.SampleRate;
                bool isFloat = _loopbackCapture.WaveFormat.Encoding == WaveFormatEncoding.IeeeFloat ||
                               _loopbackCapture.WaveFormat.BitsPerSample == 32;

                short[] pcm16;

                if (isFloat)
                {
                    int totalSamples = e.BytesRecorded / 4;
                    pcm16 = new short[totalSamples];
                    for (int i = 0, j = 0; i < e.BytesRecorded; i += 4, j++)
                    {
                        float val = BitConverter.ToSingle(e.Buffer, i);
                        pcm16[j] = (short)Math.Clamp(val * 32767f, short.MinValue, short.MaxValue);
                    }
                }
                else
                {
                    int totalSamples = e.BytesRecorded / 2;
                    pcm16 = new short[totalSamples];
                    for (int i = 0, j = 0; i < e.BytesRecorded; i += 2, j++)
                    {
                        pcm16[j] = (short)((e.Buffer[i + 1] << 8) | e.Buffer[i]);
                    }
                }

                // Resample se taxa diferente de 48000
                if (inRate != AUDIO_SAMPLE_RATE)
                {
                    pcm16 = Resample(pcm16, inRate, AUDIO_SAMPLE_RATE, inChannels);
                }

                // Converter mono para stereo se necessário
                if (inChannels == 1)
                {
                    short[] stereo = new short[pcm16.Length * 2];
                    for (int i = 0, j = 0; i < pcm16.Length; i++, j += 2)
                    {
                        stereo[j] = pcm16[i];
                        stereo[j + 1] = pcm16[i];
                    }
                    pcm16 = stereo;
                }

                // Gravar áudio isolado se solicitado
                if (_waveFileLoopback != null)
                {
                    byte[] raw = new byte[pcm16.Length * 2];
                    Buffer.BlockCopy(pcm16, 0, raw, 0, raw.Length);
                    _waveFileLoopback.Write(raw, 0, raw.Length);
                    _waveFileLoopback.Flush();
                }

                // Enfileirar amostras stereo
                for (int i = 0; i < pcm16.Length; i++)
                {
                    _loopbackQueue.Enqueue(pcm16[i]);
                }

                // Controle de overflow
                while (_loopbackQueue.Count > MAX_BUFFER_SAMPLES)
                {
                    _loopbackQueue.TryDequeue(out _);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Loopback processing error: " + ex.Message);
            }
        }

        private void Mic_DataAvailable(object? sender, WaveInEventArgs e)
        {
            if (IsPaused || _micCapture == null) return;

            try
            {
                if (_waveFileMic != null)
                {
                    _waveFileMic.Write(e.Buffer, 0, e.BytesRecorded);
                    _waveFileMic.Flush();
                }

                int inChannels = _micCapture.WaveFormat.Channels;
                int inRate = _micCapture.WaveFormat.SampleRate;

                int sampleCount = e.BytesRecorded / 2;
                short[] pcm16 = new short[sampleCount];
                for (int i = 0, j = 0; i < e.BytesRecorded; i += 2, j++)
                {
                    pcm16[j] = (short)((e.Buffer[i + 1] << 8) | e.Buffer[i]);
                }

                if (inRate != AUDIO_SAMPLE_RATE)
                {
                    pcm16 = Resample(pcm16, inRate, AUDIO_SAMPLE_RATE, inChannels);
                }

                // Expandir mono para stereo (L, R)
                short[] stereo = inChannels == 1 ? new short[pcm16.Length * 2] : pcm16;
                if (inChannels == 1)
                {
                    for (int i = 0, j = 0; i < pcm16.Length; i++, j += 2)
                    {
                        stereo[j] = pcm16[i];
                        stereo[j + 1] = pcm16[i];
                    }
                }

                for (int i = 0; i < stereo.Length; i++)
                {
                    _micQueue.Enqueue(stereo[i]);
                }

                while (_micQueue.Count > MAX_BUFFER_SAMPLES)
                {
                    _micQueue.TryDequeue(out _);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Mic processing error: " + ex.Message);
            }
        }

        private static short[] Resample(short[] input, int inRate, int outRate, int channels)
        {
            if (inRate == outRate || input.Length == 0) return input;
            int inFrames = input.Length / channels;
            int outFrames = (int)((long)inFrames * outRate / inRate);
            if (outFrames <= 0) return input;

            short[] output = new short[outFrames * channels];
            double ratio = (double)inFrames / outFrames;

            for (int i = 0; i < outFrames; i++)
            {
                int srcIdx = (int)(i * ratio);
                if (srcIdx >= inFrames) srcIdx = inFrames - 1;

                for (int ch = 0; ch < channels; ch++)
                {
                    output[i * channels + ch] = input[srcIdx * channels + ch];
                }
            }
            return output;
        }

        private void RecordScreen()
        {
            var stopwatch = new Stopwatch();
            var buffer = new byte[width * height * 4];

            Task? videoWriteTask = null;

            var isFirstFrame = true;
            var shotsTaken = 0;
            var timeTillNextFrame = TimeSpan.Zero;
            stopwatch.Start();

            double fps = (double)(decimal)writer.FramesPerSecond;
            int sampleFramesPerVideoFrame = (int)Math.Round(AUDIO_SAMPLE_RATE / fps);
            byte[] audioBlockBuffer = new byte[sampleFramesPerVideoFrame * AUDIO_CHANNELS * 2];

            while (!stopThread.WaitOne(timeTillNextFrame))
            {
                if (IsPaused)
                {
                    Thread.Sleep(30);
                    continue;
                }

                Screenshot(buffer);
                shotsTaken++;

                if (!isFirstFrame && videoWriteTask != null)
                {
                    videoWriteTask.Wait();
                }

                videoWriteTask = videoStream.WriteFrameAsync(true, buffer, 0, buffer.Length);

                // Mixar e gravar áudio correspondente a este quadro de vídeo
                if (audioStream != null)
                {
                    float maxSample = 0;

                    for (int f = 0; f < sampleFramesPerVideoFrame; f++)
                    {
                        short loopL = 0, loopR = 0;
                        if (_loopbackCapture != null)
                        {
                            _loopbackQueue.TryDequeue(out loopL);
                            _loopbackQueue.TryDequeue(out loopR);
                        }

                        short micL = 0, micR = 0;
                        if (_micCapture != null && !Mute)
                        {
                            _micQueue.TryDequeue(out micL);
                            _micQueue.TryDequeue(out micR);
                        }

                        int mixL = loopL + micL;
                        int mixR = loopR + micR;
                        short outL = (short)Math.Clamp(mixL, short.MinValue, short.MaxValue);
                        short outR = (short)Math.Clamp(mixR, short.MinValue, short.MaxValue);

                        int byteIdx = f * 4;
                        audioBlockBuffer[byteIdx] = (byte)(outL & 0xFF);
                        audioBlockBuffer[byteIdx + 1] = (byte)((outL >> 8) & 0xFF);
                        audioBlockBuffer[byteIdx + 2] = (byte)(outR & 0xFF);
                        audioBlockBuffer[byteIdx + 3] = (byte)((outR >> 8) & 0xFF);

                        float aL = Math.Abs(outL) / 32768f;
                        float aR = Math.Abs(outR) / 32768f;
                        if (aL > maxSample) maxSample = aL;
                        if (aR > maxSample) maxSample = aR;
                    }

                    audioStream.WriteBlock(audioBlockBuffer, 0, audioBlockBuffer.Length);
                    PeakVolumeChanged(new OnPeakVolumeChangedArgs { Volume = (int)(maxSample * 100) });
                }

                var effectiveElapsed = stopwatch.Elapsed - _totalPausedTime;
                double fpsDouble = (double)(decimal)writer.FramesPerSecond;
                timeTillNextFrame = TimeSpan.FromSeconds(shotsTaken / fpsDouble - effectiveElapsed.TotalSeconds);
                if (timeTillNextFrame < TimeSpan.Zero)
                {
                    timeTillNextFrame = TimeSpan.Zero;
                }

                isFirstFrame = false;
            }

            stopwatch.Stop();

            if (!isFirstFrame && videoWriteTask != null)
            {
                videoWriteTask.Wait();
            }
        }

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

        public void Dispose()
        {
            stopThread.Set();
            screenThread.Join();

            if (_waveFileLoopback != null)
            {
                _waveFileLoopback.Dispose();
                _waveFileLoopback = null;
            }

            if (_waveFileMic != null)
            {
                _waveFileMic.Dispose();
                _waveFileMic = null;
            }

            if (_loopbackCapture != null)
            {
                try
                {
                    _loopbackCapture.StopRecording();
                    _loopbackCapture.DataAvailable -= Loopback_DataAvailable;
                    _loopbackCapture.Dispose();
                }
                catch { }
                _loopbackCapture = null;
            }

            if (_micCapture != null)
            {
                try
                {
                    _micCapture.StopRecording();
                    _micCapture.DataAvailable -= Mic_DataAvailable;
                    _micCapture.Dispose();
                }
                catch { }
                _micCapture = null;
            }

            writer.Close();
            stopThread.Dispose();
        }

        protected virtual void PeakVolumeChanged(OnPeakVolumeChangedArgs e)
        {
            OnPeakVolumeChanged?.Invoke(this, e);
        }

        public event EventHandler<OnPeakVolumeChangedArgs>? OnPeakVolumeChanged;
    }

    public class OnPeakVolumeChangedArgs : EventArgs
    {
        public int Volume { get; set; }
    }
}
