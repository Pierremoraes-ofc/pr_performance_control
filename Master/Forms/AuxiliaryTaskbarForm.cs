using System.Globalization;
using FontAwesome.Sharp;
using Master.Models;
using Master.Services;
using Kind = Master.Models.AuxiliaryTaskbarItemKind;

namespace Master.Forms;

internal sealed partial class AuxiliaryTaskbarForm : Form
{
    private readonly TaskbarStrip _strip;
    private readonly Panel _itemGap = new() { Margin = Padding.Empty, TabStop = false };
    private readonly ToolTip _tips = new();
    private readonly ContextMenuStrip _context = new();
    private readonly List<(AuxiliaryTaskbarItem Item, TaskbarButton Button)> _items = [];
    private readonly Dictionary<string, WeatherForecastData> _forecasts = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, DateTime> _nextForecast = new(StringComparer.OrdinalIgnoreCase);
    private Font? _barFont;
    private AuxiliaryTaskbarConfig _config;
    private ToolStripDropDown? _popup;
    private readonly HashSet<ToolStripDropDown> _closedPopups = [];
    private int _menuRequest;
    private Color _ink, _accent;
    private bool Vertical => _config.Edge is ShortcutBarEdge.Left or ShortcutBarEdge.Right;
    private int IconSize => Math.Max(8, Math.Min(Math.Clamp(_config.IconSize, 12, 64),
        Math.Clamp(_config.Thickness, 28, 220) - 10));

    internal AuxiliaryTaskbarForm(AuxiliaryTaskbarConfig config, Action edit, Action hide)
    {
        _config = config;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.None;
        _strip = new TaskbarStrip(this) { Dock = DockStyle.Fill, WrapContents = false, AutoScroll = true };
        _itemGap.Paint += (_, e) => PaintSurface(e.Graphics, e.ClipRectangle, ItemOrigin(_itemGap));
        Controls.Add(_strip);
        _context.Items.Add("Configurar barra", null, (_, _) => edit());
        _context.Items.Add("Ocultar barra", null, (_, _) => hide());
        ContextMenuStrip = _context;
        _strip.ContextMenuStrip = _context;
        _hoverTimer.Tick += (_, _) => TrackMenuHover();
        _visualTimer.Tick += (_, _) => RefreshEffects();
        RefreshConfig(config);
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var parameters = base.CreateParams;
            parameters.ExStyle |= 0x08000000 | 0x80; // Auxiliary window, without task-switcher entry or activation on click.
            return parameters;
        }
    }

    internal void RefreshConfig(AuxiliaryTaskbarConfig config)
    {
        _config = config;
        _menuRequest++;
        ResetMenuHover();
        _reservationNeedsLayout = true;
        _popup?.Close();
        TopMost = config.TopMost && !_reserveFullScreen;
        BackColor = ReadColor(config.Background, Color.FromArgb(32, 34, 37));
        _ink = ReadColor(config.Foreground, Color.WhiteSmoke);
        _accent = ReadColor(config.Accent, Color.FromArgb(120, 190, 114));
        Opacity = Math.Clamp(config.OpacityPercent, 30, 100) / 100d;
        _strip.FlowDirection = Vertical ? FlowDirection.TopDown : FlowDirection.LeftToRight;
        _strip.Padding = Vertical ? new Padding(3, 4, 3, 4) : new Padding(4, 3, 4, 3);
        _strip.Controls.Remove(_itemGap);
        foreach (var (_, button) in _items) button.Dispose();
        _items.Clear();
        _barFont?.Dispose();
        _barFont = new Font("Segoe UI", Math.Clamp(config.FontSize, 8, 28), FontStyle.Regular);
        _strip.SuspendLayout();
        foreach (var item in _config.Items.Where(item => !item.AlignEnd)
                     .Concat(_config.Items.Where(item => item.AlignEnd).Reverse()))
        {
            var button = CreateButton(item);
            _items.Add((item, button));
            _strip.Controls.Add(button);
        }
        int firstEnd = _items.FindIndex(entry => entry.Item.AlignEnd);
        if (firstEnd >= 0)
        {
            _strip.Controls.Add(_itemGap);
            _strip.Controls.SetChildIndex(_itemGap, firstEnd);
        }
        _strip.ResumeLayout();
        _backgroundEffects.Pause();
        _backgroundStyle = _config.Effects.ToWidgetEffects();
        UpdateVisualSubscriptions();
        RefreshPlacement();
        RefreshValues();
        Invalidate(true);
    }

    private TaskbarButton CreateButton(AuxiliaryTaskbarItem item)
    {
        var button = new TaskbarButton(this, item)
        {
            Font = _barFont, Cursor = Cursors.Hand, TabStop = false, Margin = new Padding(1),
            AccessibleName = item.Name, ContextMenuStrip = _context
        };
        if (_config.OpenMenusOnHover && HasPreview(item))
        {
            button.MouseEnter += (_, _) => BeginMenuTracking();
        }
        else _tips.SetToolTip(button, item.Name);
        button.Click += async (_, _) =>
        {
            if (button.Display == AuxiliaryTaskbarDisplay.MediaControls)
            {
                if (button.HitMediaButton(button.PointToClient(Cursor.Position)) is { } command)
                    await MediaWidgetPlayback.SendAsync(command);
            }
            else if (button.Display != AuxiliaryTaskbarDisplay.AudioWave)
                await ActivateItem(item, button, preview: false);
        };
        return button;
    }

    internal static Bitmap WindowsIcon(int size)
    {
        var image = new Bitmap(size, size);
        using var graphics = Graphics.FromImage(image);
        Color[] colors = [Color.FromArgb(242, 80, 34), Color.FromArgb(127, 186, 0),
            Color.FromArgb(0, 164, 239), Color.FromArgb(255, 185, 0)];
        int square = (size - 2) / 2;
        for (int i = 0; i < colors.Length; i++)
        {
            using var brush = new SolidBrush(colors[i]);
            graphics.FillRectangle(brush, (i % 2) * (square + 2), (i / 2) * (square + 2), square, square);
        }
        return image;
    }

    internal void RefreshPlacement()
    {
        var screen = Screen.AllScreens.FirstOrDefault(item => item.DeviceName == _config.Monitor) ?? Screen.PrimaryScreen;
        if (screen == null) return;
        Rectangle area = TryReserveArea(screen, out var reserved) ? reserved : screen.WorkingArea;
        var placement = CalculateBounds(_config, area);
        if (Bounds != placement)
        {
            _popup?.Close();
            Bounds = placement;
        }
        SyncGlassBackdrop();
    }

    internal static Rectangle CalculateBounds(AuxiliaryTaskbarConfig config, Rectangle area)
    {
        bool vertical = config.Edge is ShortcutBarEdge.Left or ShortcutBarEdge.Right;
        int axis = Math.Max(1, vertical ? area.Height : area.Width);
        int cross = Math.Max(1, vertical ? area.Width : area.Height);
        int length = Math.Min(axis, Math.Max(100, axis * Math.Clamp(config.LengthPercent, 15, 100) / 100));
        int thickness = Math.Min(cross, Math.Clamp(config.Thickness, 28, 220));
        int inset = config.Alignment switch { ShortcutBarAlignment.Start => 0, ShortcutBarAlignment.End => axis - length, _ => (axis - length) / 2 };
        return config.Edge switch
        {
            ShortcutBarEdge.Left => new Rectangle(area.Left, area.Top + inset, thickness, length),
            ShortcutBarEdge.Right => new Rectangle(area.Right - thickness, area.Top + inset, thickness, length),
            ShortcutBarEdge.Bottom => new Rectangle(area.Left + inset, area.Bottom - thickness, length, thickness),
            _ => new Rectangle(area.Left + inset, area.Top, length, thickness)
        };
    }

    internal void RefreshValues()
    {
        if (IsDisposed || _barFont == null) return;
        var entries = _items.Select(entry =>
        {
            entry.Button.Read();
            return (entry.Button, Width: Math.Clamp(entry.Button.PreferredDisplayWidth, 28, Math.Max(28, Math.Min(420, ClientSize.Width - 10))),
                Height: entry.Button.PreferredDisplayHeight);
        }).Where(entry => !entry.Button.HiddenForPlayback).ToArray();
        int verticalHeight = Math.Max(29, IconSize + 12);
        int occupiedHeight = entries.Sum(entry => Math.Max(entry.Height, verticalHeight) + 2);
        int occupiedWidth = entries.Sum(entry => entry.Width + 2);
        bool verticalOverflow = Vertical && occupiedHeight + _strip.Padding.Vertical > ClientSize.Height;
        bool horizontalOverflow = !Vertical && occupiedWidth + _strip.Padding.Horizontal > ClientSize.Width;
        int horizontalHeight = Math.Max(10, Height - 8 - (horizontalOverflow ? SystemInformation.HorizontalScrollBarHeight : 0));
        int verticalWidth = Math.Max(12, Width - 8 - (verticalOverflow ? SystemInformation.VerticalScrollBarWidth : 0));
        _strip.SuspendLayout();
        foreach (var (_, button) in _items)
            if (button.Visible == button.HiddenForPlayback && Visible) button.Visible = !button.HiddenForPlayback;
        foreach (var (button, width, height) in entries)
        {
            var size = Vertical ? new Size(verticalWidth, Math.Max(verticalHeight, height)) : new Size(width, horizontalHeight);
            if (button.Size != size) button.Size = size;
        }
        if (_itemGap.Parent == _strip)
        {
            int gap = Vertical ? ClientSize.Height - _strip.Padding.Vertical - occupiedHeight
                : ClientSize.Width - _strip.Padding.Horizontal - occupiedWidth;
            _itemGap.Size = Vertical ? new Size(1, Math.Max(0, gap)) : new Size(Math.Max(0, gap), 1);
            _itemGap.Visible = gap > 0;
        }
        _strip.ResumeLayout();
    }

    private string ItemText(AuxiliaryTaskbarItem item) => item.Kind switch
    {
        Kind.Start => "",
        Kind.Sensor => SensorLabel(item),
        Kind.Clock => OptionalName(item, DateTime.Now.ToString(Vertical ? "HH:mm" : "ddd HH:mm")),
        Kind.Battery => OptionalName(item, Battery()),
        Kind.Weather => OptionalName(item, Forecast(item)?.Days.FirstOrDefault() is { } today
            ? $"{today.TempMin:0}-{today.TempMax:0}°" : "—"),
        Kind.Widget => Widget(item)?.Series.FirstOrDefault(series => !string.IsNullOrEmpty(series.SensorId)) is { } sensor
            ? NamedValue(item, SensorValue(sensor.SensorId)) : (ShowLabel(item) ? item.Name : ""),
        _ => ShowLabel(item) ? item.Name : ""
    };

    private bool ShowLabel(AuxiliaryTaskbarItem item) => item.ShowName ?? _config.ShowLabels;
    private string NamedValue(AuxiliaryTaskbarItem item, string value) => ShowLabel(item) ? $"{item.Name} {value}" : value;
    private static string OptionalName(AuxiliaryTaskbarItem item, string value) => item.ShowName == true ? $"{item.Name} {value}" : value;

    private string SensorLabel(AuxiliaryTaskbarItem item)
    {
        string value;
        if (TaskbarHardwareDetails.GroupFor(item.Value) == TaskbarHardwareGroup.Fans)
        {
            int running = TaskbarHardwareDetails.CountRunningFans();
            value = running switch { 0 => "–", 1 => "1 em rotação", _ => $"{running} em rotação" };
        }
        else value = SensorValue(item.Value);
        return NamedValue(item, value);
    }

    private static string SensorValue(string id)
    {
        var hardware = HardwareMonitorService.Instance;
        if (!hardware.TryGetCurrentValue(id, out float value) || !float.IsFinite(value)) return "–";
        string unit = hardware.RegisteredSensors.FirstOrDefault(sensor => sensor.Id == id)?.Unit ?? "";
        return value.ToString(unit is "GHz" or "GB" or "V" ? "0.0" : "0", CultureInfo.CurrentCulture) +
            (unit is "" or "%" or "°C" ? unit : " " + unit);
    }

    private static string Battery()
    {
        var state = SystemInformation.PowerStatus;
        return (state.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) != 0 || state.BatteryChargeStatus == BatteryChargeStatus.Unknown
            ? (state.PowerLineStatus == PowerLineStatus.Online ? "Energia" : "Bateria –")
            : state.BatteryLifePercent.ToString("P0", CultureInfo.CurrentCulture);
    }

    private static HudWidgetConfig? Widget(AuxiliaryTaskbarItem item) => AuxiliaryTaskbarCatalog.Widget(item);

    private WeatherForecastData? Forecast(AuxiliaryTaskbarItem item)
    {
        string city = item.Value.Trim();
        if (_nextForecast.GetValueOrDefault(city) <= DateTime.UtcNow)
        {
            _nextForecast[city] = DateTime.UtcNow.AddMinutes(1);
            _ = ReadForecast(city);
        }
        return _forecasts.GetValueOrDefault(city);
    }

    private async Task ReadForecast(string city)
    {
        var forecast = WeatherService.GetActualForecast(city);
        if (forecast == null || DateTime.Now - forecast.LastUpdated > TimeSpan.FromMinutes(40))
        {
            await WeatherService.FetchWeatherAsync(city, requireResolvedLocation: true);
            forecast = WeatherService.GetActualForecast(city);
        }
        if (IsDisposed || forecast == null) return;
        _forecasts[city] = forecast;
        _nextForecast[city] = DateTime.UtcNow.AddMinutes(30);
    }

    private static Color ReadColor(string? hex, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(hex)) return fallback;
        try
        {
            var color = ColorTranslator.FromHtml(hex);
            return color.A == 255 ? color : fallback;
        }
        catch (Exception ex) when (ex is ArgumentException or System.FormatException) { return fallback; }
    }

    private static Color Blend(Color a, Color b, float t) => Color.FromArgb((int)(a.R + (b.R - a.R) * t),
        (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ReleaseReservation();
            _hoverTimer.Dispose();
            _popup?.Close();
            DisposeClosedPopups();
            _context.Dispose();
            _tips.Dispose();
            ReleaseVisuals();
            _itemGap.Dispose();
            _barFont?.Dispose();
        }
        base.Dispose(disposing);
    }
}
