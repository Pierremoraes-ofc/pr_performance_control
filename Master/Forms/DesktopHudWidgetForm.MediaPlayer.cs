using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Master.Models;
using Master.Services;

namespace Master.Forms;

public partial class DesktopHudWidgetForm
{
    internal const int MediaMinimumWidth = 205;
    internal const int MediaMinimumHeight = 64;

    private static readonly MediaCommand[] Transport =
        [MediaCommand.Previous, MediaCommand.Play, MediaCommand.Pause, MediaCommand.Stop, MediaCommand.Next];
    private static readonly MediaPlayback MediaPreview = new("Título da faixa", "Artista",
        MediaPlaybackState.Playing, 69, 239,
        MediaControls.Previous | MediaControls.Play | MediaControls.Pause | MediaControls.Stop | MediaControls.Next,
        MediaPlayerSource.WindowsMediaPlayer);
    private static readonly float[] PreviewWave =
        [0.08f, 0.22f, 0.53f, 0.86f, 0.64f, 0.32f, 0.13f, 0.05f, 0.17f, 0.38f, 0.62f, 0.42f, 0.21f, 0.08f];

    private bool _mediaSubscribed;
    private MediaCommand? _pressedMediaButton;
    private bool IsMediaPlayer => !_isInteractiveOverlay && _config?.GraphStyle == HudGraphStyle.MediaPlayer;

    private void SyncMediaPlayback()
    {
        if (_isPreview) return;
        if (IsMediaPlayer && Visible && IsHandleCreated && !IsDisposed)
        {
            MediaWidgetPlayback.Subscribe(RenderToScreen, _config.MediaShowWave);
            _mediaSubscribed = true;
        }
        else
        {
            StopMediaPlaybackUpdates();
        }
    }

    private void StopMediaPlaybackUpdates()
    {
        if (!_mediaSubscribed) return;
        MediaWidgetPlayback.Unsubscribe(RenderToScreen);
        _mediaSubscribed = false;
    }

    private readonly struct MediaLayout(int width, int height, bool showArc, bool showWave, bool showPlayer)
    {
        public float Scale { get; } = Math.Min(width / 310f, height / (showWave ? 114f : 100f));
        public float Top => (height - 100 * Scale) / 2 - (showWave ? 9 * Scale : 0);
        public float Left => (showArc ? 55 : 8) * Scale;
        public float Right => width - 11 * Scale;
        public float RuleY => Top + (showPlayer ? 49 : 45) * Scale;
        public RectangleF Button(int index) => new(Left + index * 19 * Scale, RuleY + Scale, 19 * Scale, 20 * Scale);
    }

    private MediaLayout GetMediaLayout(int width, int height) =>
        new(width, height, _config.MediaShowArc, _config.MediaShowWave, _config.MediaShowPlayerName);

    private MediaCommand? HitMediaButton(Point location)
    {
        if (!IsMediaPlayer) return null;
        var layout = GetMediaLayout(Width, Height);
        for (int i = 0; i < Transport.Length; i++)
            if (layout.Button(i).Contains(location)) return Transport[i];
        return null;
    }

    private bool PressMediaButton(Point location)
    {
        if (HitMediaButton(location) is not { } command) return false;
        _pressedMediaButton = command;
        Capture = true;
        return true;
    }

    private bool ReleaseMediaButton(MouseEventArgs e)
    {
        if (_pressedMediaButton is not { } command || e.Button != MouseButtons.Left) return false;
        _pressedMediaButton = null;
        Capture = false;
        if (!_config.IsFrozen && HitMediaButton(e.Location) == command)
            _ = MediaWidgetPlayback.SendAsync(command);
        return true;
    }

    private void RenderMediaPlayer(Graphics g, int width, int height)
    {
        MediaPlayback? playback = _isPreview ? MediaPreview : MediaWidgetPlayback.Current;
        if (_config.MediaOnlyWhilePlaying && playback?.State != MediaPlaybackState.Playing) return;

        var layout = GetMediaLayout(width, height);
        float scale = layout.Scale;
        if (scale <= 0) return;

        double position = _isPreview ? MediaPreview.Position : MediaWidgetPlayback.Position;
        double duration = playback?.Duration ?? 0;
        float progress = position >= 0 && duration > 0 ? (float)Math.Clamp(position / duration, 0, 1) : 0;
        Color ink = _config.GetTitleColor();
        float left = layout.Left, right = layout.Right, ruleY = layout.RuleY;
        float availableWidth = right - left;

        using var textBrush = new SolidBrush(ink);
        using var quietBrush = new SolidBrush(Color.FromArgb(160, ink));
        using var disabledBrush = new SolidBrush(Color.FromArgb(92, ink));
        using var trackPen = new Pen(Color.FromArgb(110, ink), Math.Max(0.8f, scale * 0.75f));
        using var progressPen = new Pen(ink, Math.Max(0.9f, scale));
        using var font = new Font("Segoe UI", 11 * scale, FontStyle.Regular, GraphicsUnit.Pixel);
        using var captionFont = new Font("Segoe UI", 9.5f * scale, FontStyle.Regular, GraphicsUnit.Pixel);
        using var textFormat = new StringFormat { FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter };

        var previous = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        if (!_isPreview && !_config.IsFrozen)
        {
            // The layered window needs a nonzero alpha beneath its small transport hit targets.
            using var hitBrush = new SolidBrush(Color.FromArgb(1, ink));
            g.FillRectangle(hitBrush, left, ruleY - 16 * scale, availableWidth, 37 * scale);
        }

        if (_config.MediaShowArc)
        {
            var arc = new RectangleF(-20 * scale, layout.Top + 13 * scale, 66 * scale, 66 * scale);
            using var arcTrack = new Pen(Color.FromArgb(90, ink), 6 * scale);
            using var arcFill = new Pen(ink, 6 * scale);
            g.DrawArc(arcTrack, arc, -50, 135);
            if (progress > 0) g.DrawArc(arcFill, arc, 85 - 135 * progress, 135 * progress);
        }

        string artist = playback?.Artist ?? "";
        string title = playback?.Title ?? "";
        if (string.IsNullOrWhiteSpace(artist) && !_config.MediaShowPlayerName) artist = playback?.PlayerName ?? "";
        if (string.IsNullOrWhiteSpace(title)) title = playback == null ? "Nenhuma mídia em reprodução" : "Aguardando mídia";

        if (_config.MediaShowPlayerName && playback != null)
            g.DrawString(playback.PlayerName, captionFont, quietBrush,
                new RectangleF(left, ruleY - 31 * scale, availableWidth, 13 * scale), textFormat);

        float artistWidth = string.IsNullOrWhiteSpace(artist) ? 0
            : Math.Min(availableWidth * 0.40f, g.MeasureString(artist, font).Width + 3 * scale);
        g.DrawString(artist, font, textBrush, new RectangleF(left, ruleY - 16 * scale, artistWidth, 16 * scale), textFormat);
        textFormat.Alignment = StringAlignment.Far;
        g.DrawString(title, font, textBrush,
            new RectangleF(left + artistWidth, ruleY - 16 * scale, availableWidth - artistWidth, 16 * scale), textFormat);
        g.DrawLine(trackPen, left, ruleY, right, ruleY);
        if (progress > 0) g.DrawLine(progressPen, left, ruleY, left + availableWidth * progress, ruleY);

        for (int i = 0; i < Transport.Length; i++)
        {
            var button = layout.Button(i);
            Brush brush = playback?.Can(Transport[i]) == true ? textBrush : disabledBrush;
            DrawMediaButton(g, Transport[i], brush, button.Left + button.Width / 2, button.Top + button.Height / 2, scale);
        }
        string time = $"{MediaTime(position)}   {MediaTime(duration > 0 ? duration : -1)}";
        g.DrawString(time, font, textBrush, new RectangleF(left + 97 * scale, ruleY + 3 * scale,
            availableWidth - 97 * scale, 16 * scale), textFormat);

        if (_config.MediaShowWave)
            DrawMediaWave(g, _isPreview ? PreviewWave : MediaWidgetPlayback.Signal, quietBrush, left, right, ruleY + 37 * scale, scale);

        if (!_isPreview && !_config.IsFrozen) DrawTransparentWidgetGrip(g, quietBrush);

        g.Restore(previous);
    }

    private static string MediaTime(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds < 0 || seconds >= TimeSpan.MaxValue.TotalSeconds) return "–:––";
        var time = TimeSpan.FromSeconds(Math.Floor(seconds));
        return time.TotalHours >= 1 ? $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}" : $"{time.Minutes}:{time.Seconds:00}";
    }

    private static void DrawMediaButton(Graphics g, MediaCommand command, Brush brush, float x, float y, float s)
    {
        void Bar(float offset, float width) => g.FillRectangle(brush, x + offset * s, y - 4 * s, width * s, 8 * s);
        void Triangle(float tip, float back) => g.FillPolygon(brush,
            [new PointF(x + tip * s, y), new PointF(x + back * s, y - 4.5f * s), new PointF(x + back * s, y + 4.5f * s)]);

        switch (command)
        {
            case MediaCommand.Play: Triangle(4, -3); break;
            case MediaCommand.Pause: Bar(-3.5f, 2.5f); Bar(1, 2.5f); break;
            case MediaCommand.Stop: Bar(-4, 8); break;
            case MediaCommand.Previous: Bar(-4.5f, 1.5f); Triangle(-3, 3.5f); break;
            case MediaCommand.Next: Triangle(3, -3.5f); Bar(3, 1.5f); break;
        }
    }

    private static void DrawMediaWave(Graphics g, float[] signal, Brush brush, float left, float right, float centerY, float scale)
    {
        if (signal.Length == 0) return;
        float slot = (right - left) / signal.Length;
        float barWidth = Math.Min(slot * 0.58f, 3 * scale);
        for (int i = 0; i < signal.Length; i++)
        {
            float extent = Math.Clamp(signal[i], 0, 1) * 11 * scale;
            if (extent > 0.5f)
                g.FillRectangle(brush, left + i * slot + (slot - barWidth) / 2, centerY - extent, barWidth, 2 * extent);
        }
    }
}
