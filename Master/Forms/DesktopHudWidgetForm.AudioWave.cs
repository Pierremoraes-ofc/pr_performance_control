using Master.Models;
using Master.Services;

namespace Master.Forms;

public partial class DesktopHudWidgetForm
{
    internal const int AudioWaveMinimumWidth = 160;
    internal const int AudioWaveMinimumHeight = 32;

    private static readonly AudioWaveLevel[] WavePreview = CreateWavePreview();

    private bool _audioWaveSubscribed;
    private bool IsAudioWave => !_isInteractiveOverlay && _config?.GraphStyle == HudGraphStyle.AudioWave;
    private bool UsesTransparentDesign => IsMediaPlayer || IsAudioWave;

    private void SyncAudioWave()
    {
        bool listen = !_isPreview && IsAudioWave && Visible && IsHandleCreated && !IsDisposed;
        if (listen == _audioWaveSubscribed) return;

        if (listen)
        {
            DesktopAudioWave.Subscribe(RenderToScreen);
            _audioWaveSubscribed = true;
        }
        else
        {
            StopAudioWave();
        }
    }

    private void StopAudioWave()
    {
        if (!_audioWaveSubscribed) return;
        DesktopAudioWave.Unsubscribe(RenderToScreen);
        _audioWaveSubscribed = false;
    }

    private void RenderAudioWave(Graphics g, int width, int height)
    {
        var levels = DesktopAudioWave.Current;
        if (_isPreview && levels.Length == 0) levels = WavePreview;
        Color color = _config.GetTitleColor();
        const int padding = 6;
        float center = height * .64f;
        float usableWidth = width - 2 * padding;
        using var ink = new SolidBrush(color);

        if (!_isPreview && !_config.IsFrozen)
        {
            // Keep the center line draggable when the sound is quiet.
            using var hit = new SolidBrush(Color.FromArgb(1, color));
            g.FillRectangle(hit, padding, center - 7, usableWidth, 14);
            DrawTransparentWidgetGrip(g, ink);
        }

        DrawWaveBars(g, width, height, color, _config, levels);
    }

    internal static void DrawWaveBars(Graphics g, int width, int height, Color color, HudWidgetConfig config, AudioWaveLevel[] levels)
    {
        const int padding = 6;
        float center = height * .64f;
        float maxExtent = center - padding;
        float usableWidth = width - 2 * padding;
        if (maxExtent <= 0 || usableWidth <= 0) return;
        using var line = new Pen(Color.FromArgb(color.A * 85 / 255, color));
        g.DrawLine(line, padding, center, width - padding, center);
        if (levels.Length == 0) return;

        float slot = usableWidth / levels.Length;
        float barWidth = Math.Min(Math.Clamp(config.AudioWaveBarWidth, 1, HudWidgetConfig.MaxAudioWaveBarWidth), Math.Max(1, slot * .75f));
        int gateDb = Math.Clamp(config.AudioWaveGateDb, HudWidgetConfig.MinAudioWaveGateDb, HudWidgetConfig.MaxAudioWaveGateDb);
        float gate = MathF.Pow(10, gateDb / 20f);
        float amount = (gateDb - HudWidgetConfig.MinAudioWaveGateDb) / (float)(HudWidgetConfig.MaxAudioWaveGateDb - HudWidgetConfig.MinAudioWaveGateDb);
        float contrast = 1.20f * MathF.Sqrt(amount);
        float bass = Gain(config.AudioWaveBassGain), mid = Gain(config.AudioWaveMidGain), treble = Gain(config.AudioWaveTrebleGain);
        using var ink = new SolidBrush(color);
        for (int i = 0; i < levels.Length; i++)
        {
            float extent = maxExtent * levels[i].Height(bass, mid, treble, gate, contrast);
            if (extent < 1.2f) continue;
            float x = MathF.Round(padding + i * slot + (slot - barWidth) / 2);
            g.FillRectangle(ink, x, center - extent, barWidth, extent - .5f);
            g.FillRectangle(ink, x, center + 1.5f, barWidth, extent * .46f);
        }

        static float Gain(int percent) => Math.Clamp(percent, 0, HudWidgetConfig.MaxAudioWaveGain) * .01f;
    }

    private static AudioWaveLevel[] CreateWavePreview()
    {
        var levels = new AudioWaveLevel[MediaAudioWave.Capacity];
        AddPeak(5, 14, .53f, .10f, .02f);
        AddPeak(25, 7, .02f, .10f, .36f);
        AddPeak(38, 22, .15f, .43f, .10f);
        AddPeak(72, 5, .02f, .07f, .22f);
        AddPeak(81, 10, .30f, .05f, .40f);
        return levels;

        void AddPeak(int start, int length, float bass, float mid, float treble)
        {
            for (int i = 0; i < length; i++)
            {
                float curve = MathF.Sin(MathF.PI * (i + 1) / (length + 1));
                levels[start + i] = new AudioWaveLevel(0,
                    new AudioWaveBand(bass * curve, 0, .6f), new AudioWaveBand(mid * curve, 0, .6f), new AudioWaveBand(treble * curve, 0, .6f));
            }
        }
    }

    private void DrawTransparentWidgetGrip(Graphics g, Brush brush)
    {
        if (_resizeGripBounds.IsEmpty) return;
        var grip = _resizeGripBounds;
        g.FillPolygon(brush, [new Point(grip.Right - 10, grip.Bottom - 2),
            new Point(grip.Right - 2, grip.Bottom - 10), new Point(grip.Right - 2, grip.Bottom - 2)]);
    }
}
