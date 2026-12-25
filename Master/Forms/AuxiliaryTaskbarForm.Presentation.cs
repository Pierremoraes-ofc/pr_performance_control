using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Text.Json;
using FontAwesome.Sharp;
using Master.Models;
using Master.Services;
using Master.Services.Hardware;
using Display = Master.Models.AuxiliaryTaskbarDisplay;
using Kind = Master.Models.AuxiliaryTaskbarItemKind;

namespace Master.Forms;

internal sealed partial class AuxiliaryTaskbarForm
{
    private readonly System.Windows.Forms.Timer _visualTimer = new() { Interval = 40 };
    private readonly HudVisualEffects _backgroundEffects = new();
    private HudWidgetConfig _backgroundStyle = new();
    private DesktopHudGlassBackdrop? _glassBackdrop;
    private (Rectangle Bounds, int Mode, int Density, Color Tint, bool TopMost)? _lastGlass;
    private bool _mediaSubscribed, _waveSubscribed;

    private void UpdateVisualSubscriptions()
    {
        bool visible = Visible && !Disposing && !_reserveFullScreen;
        bool media = visible && _items.Any(entry => entry.Button.NeedsMedia);
        bool wave = visible && _items.Any(entry => entry.Button.Display == Display.AudioWave);
        if (media != _mediaSubscribed)
        {
            _mediaSubscribed = media;
            if (media) MediaWidgetPlayback.Subscribe(UpdateMediaItems, showWave: false);
            else MediaWidgetPlayback.Unsubscribe(UpdateMediaItems);
        }
        if (wave != _waveSubscribed)
        {
            _waveSubscribed = wave;
            if (wave) DesktopAudioWave.Subscribe(UpdateWaveItems);
            else DesktopAudioWave.Unsubscribe(UpdateWaveItems);
        }
        _visualTimer.Enabled = visible && (Animates(_backgroundStyle) || _items.Any(entry => entry.Button.Animates));
        if (!visible)
        {
            _backgroundEffects.Pause();
            foreach (var (_, button) in _items) button.PauseEffects();
        }
    }

    private static bool Animates(HudWidgetConfig config) =>
        config.EnableHoverGlowEffect || config.EnableBreathingEffect || config.EnableBadContactEffect;

    private void UpdateMediaItems()
    {
        if (IsDisposed || !Visible) return;
        if (_items.Any(entry => entry.Button.Visible == entry.Button.HiddenForPlayback)) RefreshValues();
        foreach (var (_, button) in _items)
        {
            if (!button.NeedsMedia || !button.Visible) continue;
            button.Read();
            button.Invalidate();
        }
    }

    private void UpdateWaveItems()
    {
        foreach (var (_, button) in _items)
            if (button.Display == Display.AudioWave && button.Visible) button.Invalidate();
    }

    private void RefreshEffects()
    {
        var pointer = Cursor.Position;
        bool hovered = Bounds.Contains(pointer) && GetAncestor(WindowFromPoint(pointer), 2) == Handle;
        if (Animates(_backgroundStyle) && _backgroundEffects.Update(_backgroundStyle, hovered)) Invalidate(true);
        foreach (var (_, button) in _items)
            if (button.Animates && button.Visible) button.UpdateEffects(hovered && button.Bounds.Contains(_strip.PointToClient(pointer)));
    }

    private bool NativeGlass => _config.GlassStyle is >= 3 and <= 6;

    internal void SetDesktopLayer(bool active)
    {
        TopMost = (active || _config.TopMost) && !_reserveFullScreen;
        SyncGlassBackdrop();
    }

    private void SyncGlassBackdrop()
    {
        if (!Visible || !IsHandleCreated || !NativeGlass || _reserveFullScreen)
        {
            if (_glassBackdrop is { IsVisible: true }) _glassBackdrop.Hide();
            _lastGlass = null;
            if (!Disposing && !IsDisposed)
            {
                double opacity = Math.Clamp(_config.OpacityPercent, 30, 100) / 100d;
                if (_config.GlassStyle == 2) opacity *= .64 + Math.Clamp(_config.GlassBlur, 1, 100) * .0026;
                Opacity = opacity;
            }
            return;
        }
        int density = Math.Clamp(_config.GlassBlur, 1, 100);
        Color tint = ReadColor(_config.GlassTint, BackColor);
        int mode = _config.GlassStyle;
        var state = (Bounds, mode, density, tint, TopMost);
        if (_lastGlass != state)
        {
            _glassBackdrop ??= new DesktopHudGlassBackdrop();
            _glassBackdrop.Topmost = TopMost;
            _glassBackdrop.UpdateGeometry(Left, Top, Width, Height, 0);
            if (!_glassBackdrop.IsVisible) _glassBackdrop.Show();
            var window = new System.Windows.Interop.WindowInteropHelper(_glassBackdrop).Handle;
            var glassColor = (Math.Clamp(density * 2, 8, 220) << 24) | tint.B << 16 | tint.G << 8 | tint.R;
            _glassBackdrop.ApplyAccent(mode == 6 ? 4 : mode, glassColor);
            DesktopHudGlassBackdrop.SetWindowPos(window, Handle, Left, Top, Width, Height, 0x0010); // SWP_NOACTIVATE
            _lastGlass = state;
        }
        // The glass sits immediately behind the WinForms surface and shows through its tinted overlay.
        Opacity = Math.Clamp(_config.OpacityPercent / 100d * (.36 + density * .0033), .12, .73);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (_config == null) base.OnPaintBackground(e);
        else PaintSurface(e.Graphics, e.ClipRectangle, Point.Empty);
    }

    private Point ItemOrigin(Control item) => new(_strip.Left + item.Left, _strip.Top + item.Top);

    private void PaintSurface(Graphics graphics, Rectangle clip, Point origin)
    {
        var area = ClientRectangle;
        area.Offset(-origin.X, -origin.Y);
        int style = _config.GlassStyle;
        Color tint = ReadColor(_config.GlassTint, BackColor);
        var surface = style == 0 ? BackColor : Blend(BackColor, tint, .55f);
        var color = _backgroundEffects.Apply(_backgroundStyle, HudEffectTarget.Background, surface);
        surface = color.A == 255 ? color : Blend(Color.Black, color, color.A / 255f);
        if (style == 0 || area.Width < 2 || area.Height < 2)
        {
            using var brush = new SolidBrush(surface);
            graphics.FillRectangle(brush, clip);
        }
        else
        {
            float strength = Math.Clamp(_config.GlassBlur, 1, 100) / 100f;
            using var brush = new LinearGradientBrush(area,
                Blend(surface, Color.White, (style == 6 ? .38f : .18f) * strength),
                Blend(surface, Color.Black, .27f * strength),
                Vertical ? LinearGradientMode.Horizontal : LinearGradientMode.Vertical);
            graphics.FillRectangle(brush, clip);
        }
        if (area.Width > 1 && area.Height > 1 && (_config.BorderColor != null || style != 0 || HasBorderEffect()))
        {
            Color border = ReadColor(_config.BorderColor, style == 0 ? _accent : Blend(surface, Color.White, .22f));
            using var pen = new Pen(_backgroundEffects.Apply(_backgroundStyle, HudEffectTarget.Border, border));
            graphics.DrawRectangle(pen, area.Left, area.Top, area.Width - 1, area.Height - 1);
        }
    }

    private bool HasBorderEffect() => ((_config.Effects.Glow | _config.Effects.Flicker | _config.Effects.Pulse) & HudEffectTarget.Border) != 0;

    private void ReleaseVisuals()
    {
        _visualTimer.Dispose();
        if (_mediaSubscribed) MediaWidgetPlayback.Unsubscribe(UpdateMediaItems);
        if (_waveSubscribed) DesktopAudioWave.Unsubscribe(UpdateWaveItems);
        _mediaSubscribed = _waveSubscribed = false;
        _backgroundEffects.Pause();
        _glassBackdrop?.Close();
        _glassBackdrop = null;
    }

    private sealed class TaskbarStrip(AuxiliaryTaskbarForm owner) : FlowLayoutPanel
    {
        protected override void OnPaintBackground(PaintEventArgs e) =>
            owner.PaintSurface(e.Graphics, e.ClipRectangle, Location);
    }

    private sealed class TaskbarButton : Button
    {
        private readonly AuxiliaryTaskbarForm _owner;
        private readonly AuxiliaryTaskbarItem _item;
        private readonly HudWidgetConfig? _linked;
        private readonly HudWidgetConfig _style;
        private readonly HudVisualEffects _effects = new();
        private readonly Bitmap _icon;
        private readonly bool _colorIcon;
        private readonly Dictionary<IconChar, Bitmap> _controls = [];
        private readonly Queue<float> _samples = new();
        private readonly HudWidgetConfig? _wave;
        private readonly DesktopHudWidgetForm? _widget;
        private readonly bool _widgetAnimates;
        private readonly string _metricId;
        private BarMetric? _metric;
        private float[] _history = [];
        private float _scale;
        private long _nextSample;
        private int? _controlValue;
        private bool _readControl;
        private bool _hovered;

        internal TaskbarButton(AuxiliaryTaskbarForm owner, AuxiliaryTaskbarItem item)
        {
            _owner = owner;
            FlatStyle = FlatStyle.Flat;
            _item = item;
            _linked = Widget(item);
            _style = item.Effects.ToWidgetEffects();
            Display = AuxiliaryTaskbarCatalog.Display(item);
            _metricId = MetricId();
            var source = item.IconPng != null || item.Kind == Kind.Shortcut && item.BuiltInIcon == null
                ? ShortcutTargets.LoadIcon(new ShortcutBarItem { Target = item.Kind == Kind.Shortcut ? item.Value : "", IconPng = item.IconPng }, true) : null;
            var glyph = item.BuiltInIcon is int code && Enum.IsDefined((IconChar)code) ? (IconChar)code : AuxiliaryTaskbarCatalog.DefaultIcon(item);
            if (source == null && item.Kind == Kind.Start && item.BuiltInIcon == null) source = WindowsIcon(owner.IconSize);
            _colorIcon = source != null;
            _icon = source ?? glyph.ToBitmap(Color.White, owner.IconSize);
            if (Display == Display.AudioWave) _wave = item.WaveSettings ?? _linked ?? new HudWidgetConfig();
            if (Display == Display.Widget && _linked != null)
            {
                var widget = WidgetAppearance(_linked);
                _widget = new DesktopHudWidgetForm(widget, isPreview: true);
                _widgetAnimates = AuxiliaryTaskbarForm.Animates(widget);
            }
            SetStyle(ControlStyles.UserPaint | ControlStyles.Opaque | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
            // A buffered child in a layered form can copy pixels from another window.
            SetStyle(ControlStyles.DoubleBuffer | ControlStyles.OptimizedDoubleBuffer, false);
        }

        internal Display Display { get; }
        internal bool Animates => _widget == null ? AuxiliaryTaskbarForm.Animates(_style) : _widgetAnimates;
        internal bool NeedsMedia => Display == Display.MediaControls || _item.Kind == Kind.MediaPlayer || _linked?.GraphStyle == HudGraphStyle.MediaPlayer;
        internal bool HiddenForPlayback => NeedsMedia && (_item.MediaOnlyWhilePlaying ?? _linked?.MediaOnlyWhilePlaying ?? false) &&
            MediaWidgetPlayback.Current?.State != MediaPlaybackState.Playing;
        private bool Graph => Display is Display.Line or Display.Bars;
        private bool Wide => Graph || Display is Display.AudioWave or Display.Widget;
        private bool ShowIcon => Display is Display.Icon or Display.Image ||
            Display is not (Display.MediaControls or Display.AudioWave or Display.Widget) && (_item.ShowIcon ?? (!Graph && Display != Display.Label));
        private int MediaWidth => Math.Max(14, _owner.IconSize + 7);
        internal int PreferredDisplayHeight => Display == Display.Widget ? Math.Clamp(_linked?.Height ?? 36, 30, 180) :
            Display == Display.MediaControls && _owner.Width < MediaWidth * 4 + 4 ? Math.Max(56, MediaWidth * 2 + 6) : 29;
        internal int PreferredDisplayWidth => Display == Display.MediaControls ? MediaWidth * 4 + 4 :
            Wide ? Math.Clamp(_item.DisplayWidth, 50, 420) : 14 + (ShowIcon ? _owner.IconSize + 5 : 0) +
            (Text.Length == 0 ? 0 : TextRenderer.MeasureText(Text, Font).Width);

        internal void Read()
        {
            if (Display is Display.Widget or Display.AudioWave or Display.MediaControls or Display.Label or Display.Icon or Display.Image)
            {
                string caption = Display == Display.Label || Display == Display.Image && _item.ShowName == true ? _item.Name : "";
                if (Text != caption) Text = caption;
                if (Display == Display.Widget) Invalidate();
                return;
            }
            if (Display == Display.Default && _item.Metric.Length == 0)
            {
                string caption = _owner.ItemText(_item);
                if (Text != caption) Text = caption;
                return;
            }

            var (value, text, history, scale) = ReadMetric();
            string label = Graph ? (_item.ShowName ?? false ? _item.Name : "") :
                _owner.NamedValue(_item, text ?? AuxiliaryTaskbarMetrics.Format(value, _metric?.Unit ?? ""));
            if (Text != label) Text = label;
            if (!Graph) return;
            _scale = scale;
            if (history.Length > 0) _history = history;
            else if (Environment.TickCount64 >= _nextSample)
            {
                _nextSample = Environment.TickCount64 + 900;
                if (_samples.Count == 45) _samples.Dequeue();
                _samples.Enqueue(value is double number && double.IsFinite(number) ? (float)number : float.NaN);
                _history = _samples.ToArray();
            }
            Invalidate();
        }

        private string MetricId()
        {
            if (_item.Metric.Length > 0) return _item.Metric;
            return _item.Kind switch
            {
                Kind.Sensor when TaskbarHardwareDetails.GroupFor(_item.Value) == TaskbarHardwareGroup.Fans => "live:fans",
                Kind.Sensor => _item.Value,
                Kind.Widget => _linked?.GetVisibleSeries().FirstOrDefault(series => series.SensorId.Length > 0)?.SensorId ?? "",
                _ => ""
            };
        }

        private (double? Value, string? Text, float[] History, float Scale) ReadMetric()
        {
            switch (_item.Kind)
            {
                case Kind.Clock:
                    return (null, DateTime.Now.ToString(_metricId switch
                    {
                        "date" => "d", "weekday" => "dddd", "seconds" => "HH:mm:ss", _ => "HH:mm"
                    }), [], 0);
                case Kind.Battery:
                    var state = SystemInformation.PowerStatus;
                    double? charge = (state.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) != 0 ||
                        state.BatteryChargeStatus == BatteryChargeStatus.Unknown ? null : state.BatteryLifePercent * 100;
                    _metric ??= AuxiliaryTaskbarMetrics.Choices(_item).FirstOrDefault(metric => metric.Id == _metricId);
                    return _metricId == "minutes" ? (state.BatteryLifeRemaining < 0 ? null : state.BatteryLifeRemaining / 60d, null, [], 0)
                        : (charge, charge.HasValue ? $"{charge:0}%" : Battery(), [], 100);
                case Kind.Weather:
                    var days = _owner.Forecast(_item)?.Days.Take(5).ToArray() ?? [];
                    if (_metricId.Length == 0 && !Graph) return (null, days.Length > 0
                        ? $"{days[0].TempMin:0}-{days[0].TempMax:0}°" : "—", [], 0);
                    _metric ??= AuxiliaryTaskbarMetrics.Choices(_item).FirstOrDefault(metric => metric.Id == _metricId) ?? new("", "", "°C");
                    var forecast = days.Select(day => _metricId switch { "min" => day.TempMin, "rain" => day.PrecipitationProbability, _ => day.TempMax }).ToArray();
                    return (forecast.Length > 0 ? forecast[0] : null, null, forecast, _metric.Scale);
                case Kind.MediaPlayer:
                case Kind.Widget when _linked?.GraphStyle == HudGraphStyle.MediaPlayer:
                    var media = MediaWidgetPlayback.Current;
                    return (null, media == null ? "Aguardando mídia" : string.IsNullOrWhiteSpace(media.Artist)
                        ? media.Title : $"{media.Artist} · {media.Title}", [], 0);
                case Kind.WindowsControl:
                    if (!_readControl) _ = ReadControl();
                    return (_controlValue, _controlValue.HasValue ? $"{_controlValue}%" : null, [], 100);
            }
            if (_metricId.Length == 0) return (null, _item.Name, [], 0);
            if (_metricId.StartsWith("live:", StringComparison.Ordinal))
            {
                _metric ??= AuxiliaryTaskbarMetrics.Choices(_item).FirstOrDefault(metric => metric.Id == _metricId);
                return (AuxiliaryTaskbarMetrics.LiveValue(_metricId), null, [], _metric?.Scale ?? 0);
            }
            var hardware = HardwareMonitorService.Instance;
            _metric ??= hardware.RegisteredSensors.FirstOrDefault(sensor => sensor.Id == _metricId) is { } definition
                ? AuxiliaryTaskbarMetrics.FromSensor(definition) : null;
            double? value = hardware.TryGetCurrentValue(_metricId, out float sampled) && float.IsFinite(sampled)
                ? sampled : LiveHardwareSensors.Handles(_metricId) ? LiveHardwareSensors.GetValue(_metricId) : null;
            return (value, null, Graph && value.HasValue ? hardware.GetHistory(_metricId, 45) : [], _metric?.Scale ?? 0);
        }

        private async Task ReadControl()
        {
            _readControl = true;
            try
            {
                _controlValue = (await WindowsCardActions.ReadAsync(_item.Action)).Percent;
                if (!IsDisposed) Invalidate();
            }
            catch (Exception ex) when (WindowsCardActions.IsWindowsError(ex))
            { System.Diagnostics.Debug.WriteLine(ex.Message); }
            finally { _readControl = false; }
        }

        internal void UpdateEffects(bool hovered)
        {
            if (_widgetAnimates || _effects.Update(_style, hovered)) Invalidate();
        }

        internal void PauseEffects() => _effects.Pause();

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hovered = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SetClip(ClientRectangle, CombineMode.Intersect);
            _owner.PaintSurface(g, e.ClipRectangle, _owner.ItemOrigin(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            if (_hovered || _owner._popupAnchor == this)
            {
                using var hover = new SolidBrush(Color.FromArgb(62, _owner._accent));
                g.FillRectangle(hover, ClientRectangle);
            }
            Color text = _effects.Apply(_style, HudEffectTarget.Text, ReadColor(_item.TextColor, _owner._ink));
            Color glyph = _effects.Apply(_style, HudEffectTarget.Icon, ReadColor(_item.IconColor,
                ReadColor(_owner._config.IconColor, _item.Kind is Kind.Sensor or Kind.Battery ? _owner._accent : _owner._ink)));
            Color chart = _effects.Apply(_style, HudEffectTarget.Chart,
                ReadColor(_item.ChartColor, _wave != null && _linked != null ? _wave.GetTitleColor() : _owner._accent));
            if (Display == Display.MediaControls) { DrawTransport(g, glyph); return; }
            if (Display == Display.AudioWave && _wave != null)
            {
                DesktopHudWidgetForm.DrawWaveBars(g, ClientSize.Width, ClientSize.Height, chart, _wave, DesktopAudioWave.Current);
                return;
            }
            if (_widget != null) { _widget.RenderPreview(g, Width, Height, _hovered, simulateAnimation: false); return; }

            var area = Rectangle.Inflate(ClientRectangle, -6, -3);
            if (area.Width <= 0 || area.Height <= 0) return;
            if (ShowIcon)
            {
                int size = Math.Min(_owner.IconSize, Math.Min(area.Height, area.Width));
                int left = Text.Length == 0 && !Graph ? area.Left + (area.Width - size) / 2 : area.Left;
                DrawImage(g, _icon, new Rectangle(left, area.Top + (area.Height - size) / 2, size, size), glyph, !_colorIcon || _item.IconColor != null);
                if (Text.Length == 0 && !Graph) return;
                area = Rectangle.FromLTRB(left + size + 5, area.Top, area.Right, area.Bottom);
            }
            if (area.Width <= 0) return;
            if (Text.Length > 0)
            {
                using var ink = new SolidBrush(text);
                using var format = new StringFormat
                {
                    FormatFlags = StringFormatFlags.NoWrap,
                    Trimming = StringTrimming.EllipsisCharacter,
                    LineAlignment = StringAlignment.Center
                };
                int width = Graph ? Math.Min(area.Width / 2, TextRenderer.MeasureText(Text, Font).Width) : area.Width;
                g.DrawString(Text, Font, ink, new Rectangle(area.Left, area.Top, width, area.Height), format);
                area = Rectangle.FromLTRB(area.Left + width + 3, area.Top, area.Right, area.Bottom);
            }
            if (Graph) DrawChart(g, area, chart);
        }

        private HudWidgetConfig WidgetAppearance(HudWidgetConfig source)
        {
            var result = JsonSerializer.Deserialize<HudWidgetConfig>(JsonSerializer.Serialize(source))!;
            if (_item.ShowName is bool showName) result.ShowTitle = showName;
            if (_item.TextColor is string text)
            {
                result.TitleColorHex = text;
                foreach (var series in result.Series) series.LabelColorHex = series.ValueColorHex = text;
                foreach (var role in new[] { HudColorRole.LegendLabel, HudColorRole.LegendValue, HudColorRole.ClockTime, HudColorRole.ClockDay,
                    HudColorRole.ClockDate, HudColorRole.CalendarWeekday, HudColorRole.CalendarDay, HudColorRole.CalendarTodayText, HudColorRole.NotesBadge,
                    HudColorRole.WeatherDay, HudColorRole.WeatherMaximum, HudColorRole.WeatherMinimum, HudColorRole.AsciiText })
                    result.ElementColors[role] = text;
            }
            if (_item.ChartColor is string chart)
            {
                foreach (var series in result.Series) series.ColorHex = series.FillColorHex = chart;
                foreach (var role in new[] { HudColorRole.ChartFill, HudColorRole.ChartOutline, HudColorRole.ChartMarker, HudColorRole.ChartNeedle })
                    result.ElementColors[role] = chart;
            }
            if (_item.Effects.Glow != 0) { result.EnableHoverGlowEffect = true; result.HoverGlowTargets = _item.Effects.Glow; }
            if (_item.Effects.Pulse != 0)
            {
                result.EnableBreathingEffect = true;
                result.BreathingTargets = _item.Effects.Pulse;
                result.BreathingIntervalSeconds = _style.BreathingIntervalSeconds;
            }
            if (_item.Effects.Flicker != 0)
            {
                result.EnableBadContactEffect = true;
                result.BadContactTargets = _item.Effects.Flicker;
                result.FlickerIntervalSeconds = _style.FlickerIntervalSeconds;
                result.RandomizeFlickerInterval = _style.RandomizeFlickerInterval;
            }
            if (AuxiliaryTaskbarForm.Animates(_style)) result.GlowSpeed = _style.GlowSpeed;
            return result;
        }

        private void DrawChart(Graphics graphics, Rectangle area, Color color)
        {
            if (area.Width < 4 || area.Height < 5 || _history.Length == 0) return;
            var valid = _history.Where(float.IsFinite).ToArray();
            if (valid.Length == 0) return;
            float low = Math.Min(0, valid.Min()), high = _scale > 0 ? _scale : Math.Max(1, valid.Max() * 1.12f);
            float step = (area.Width - 1f) / Math.Max(1, _history.Length - 1);
            using var trace = new Pen(color, 1.35f);
            using var bars = new SolidBrush(color);
            PointF? previous = null;
            for (int i = 0; i < _history.Length; i++)
            {
                if (!float.IsFinite(_history[i])) { previous = null; continue; }
                float height = Math.Clamp((_history[i] - low) / (high - low), 0, 1) * (area.Height - 2);
                var point = new PointF(area.Left + i * step, area.Bottom - 1 - height);
                if (Display == Display.Bars)
                    graphics.FillRectangle(bars, Math.Min(point.X, area.Right - 1), point.Y,
                        Math.Max(1, Math.Min(area.Right - point.X, step * .7f)), Math.Max(1, height));
                else if (previous is PointF old) graphics.DrawLine(trace, old, point);
                else graphics.FillEllipse(bars, point.X, point.Y, 2, 2);
                previous = point;
            }
        }

        private (MediaCommand Command, IconChar Icon)[] Transport() =>
        [
            (MediaCommand.Previous, IconChar.StepBackward),
            MediaWidgetPlayback.Current?.State == MediaPlaybackState.Playing ? (MediaCommand.Pause, IconChar.Pause) : (MediaCommand.Play, IconChar.Play),
            (MediaCommand.Stop, IconChar.Stop), (MediaCommand.Next, IconChar.StepForward)
        ];

        private Rectangle MediaSlot(int index)
        {
            int columns = Width >= MediaWidth * 4 ? 4 : 2;
            int rows = 4 / columns;
            int width = Math.Max(1, Math.Min(MediaWidth, Width / columns));
            int height = Math.Max(1, Math.Min(MediaWidth, Height / rows));
            return new Rectangle((Width - width * columns) / 2 + index % columns * width,
                (Height - height * rows) / 2 + index / columns * height, width, height);
        }

        internal MediaCommand? HitMediaButton(Point point)
        {
            var transport = Transport();
            for (int i = 0; i < transport.Length; i++)
                if (MediaSlot(i).Contains(point)) return transport[i].Command;
            return null;
        }

        private void DrawTransport(Graphics graphics, Color color)
        {
            var transport = Transport();
            for (int i = 0; i < transport.Length; i++)
            {
                var (command, icon) = transport[i];
                if (!_controls.TryGetValue(icon, out var bitmap))
                    _controls[icon] = bitmap = icon.ToBitmap(Color.White, _owner.IconSize);
                var slot = MediaSlot(i);
                int size = Math.Max(7, Math.Min(_owner.IconSize, Math.Min(slot.Width, slot.Height) - 5));
                DrawImage(graphics, bitmap,
                    new Rectangle(slot.X + (slot.Width - size) / 2, slot.Y + (slot.Height - size) / 2, size, size),
                    MediaWidgetPlayback.Current?.Can(command) == true ? color : Color.FromArgb(color.A / 3, color), true);
            }
        }

        private static void DrawImage(Graphics graphics, Bitmap image, Rectangle box, Color tint, bool recolor)
        {
            float scale = Math.Min((float)box.Width / image.Width, (float)box.Height / image.Height);
            var target = new Rectangle(box.X + (int)((box.Width - image.Width * scale) / 2),
                box.Y + (int)((box.Height - image.Height * scale) / 2), Math.Max(1, (int)(image.Width * scale)),
                Math.Max(1, (int)(image.Height * scale)));
            if (!recolor && tint.A == 255) { graphics.DrawImage(image, target); return; }
            using var attributes = new ImageAttributes();
            attributes.SetColorMatrix(new ColorMatrix
            {
                Matrix00 = recolor ? 0 : 1,
                Matrix11 = recolor ? 0 : 1,
                Matrix22 = recolor ? 0 : 1,
                Matrix33 = tint.A / 255f,
                Matrix40 = recolor ? tint.R / 255f : 0,
                Matrix41 = recolor ? tint.G / 255f : 0,
                Matrix42 = recolor ? tint.B / 255f : 0
            });
            graphics.DrawImage(image, target, 0, 0, image.Width, image.Height, GraphicsUnit.Pixel, attributes);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                PauseEffects();
                _widget?.Dispose();
                _icon.Dispose();
                foreach (var bitmap in _controls.Values) bitmap.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
