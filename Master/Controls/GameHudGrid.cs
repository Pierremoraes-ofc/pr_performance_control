using System.Drawing.Drawing2D;
using Master.Models;

namespace Master.Controls;

internal sealed class GameHudGrid : Control
{
    private const int MarginSize = 9, HeaderSize = 32, SectionSize = 21, TileWidth = 105, Gap = 8, GripClearance = 16;
    private static readonly int[] RowHeights = [39, 33];
    private static readonly Color Surface = Color.FromArgb(17, 22, 33);
    private static readonly Color Background = Color.FromArgb(11, 15, 25);
    private static readonly Color Muted = Color.FromArgb(162, 178, 194);
    private static readonly Color Frame = Color.FromArgb(47, 60, 76);
    private const TextFormatFlags SingleLine = TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis |
        TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;

    private sealed record Cell(Rectangle Bounds, string Section, GameHudMetric? Metric);
    private sealed record LayoutResult(Cell[] Cells, int Height);
    private readonly Font _title = new("Segoe UI", 12, FontStyle.Bold, GraphicsUnit.Pixel);
    private readonly Font _label = new("Segoe UI", 10, FontStyle.Regular, GraphicsUnit.Pixel);
    private Font _value = new("Consolas", 14, FontStyle.Bold, GraphicsUnit.Pixel);
    private GameHudAppearance _style = new();
    private LayoutResult? _layout;
    private GameHudMetric[] _metrics = [];
    private GameHudValues? _values;
    private bool _editing;

    public GameHudGrid()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw, true);
        TabStop = false;
        BackColor = Background;
    }

    public Rectangle ResizeGrip => new(Math.Max(0, Width - 20), Math.Max(0, Height - 20), 20, 20);

    internal void SetAppearance(GameHudAppearance style)
    {
        _style = style;
        var proposed = new Font(style.FontFamily, 14, style.Bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        _value.Dispose();
        _value = proposed;
        Invalidate();
    }

    public void UpdateContent(GameHudValues? values, GameHudMetric[] metrics, bool editing = false)
    {
        if (!ReferenceEquals(_metrics, metrics))
        {
            _metrics = metrics;
            _layout = null;
        }
        if (!ReferenceEquals(_values, values) || _editing != editing || _layout == null)
        {
            _values = values;
            _editing = editing;
            Invalidate();
        }
    }

    public static Size Fit(GameHudMetric[] metrics, Size desired, Size available)
    {
        int width = Math.Clamp(desired.Width, Math.Min(135, available.Width), available.Width);
        while (width < available.Width && Pack(metrics, width, available.Height) == null)
            width = Math.Min(available.Width, width + TileWidth);

        int preferred = Pack(metrics, width, 10000)!.Height;
        int height = Math.Clamp(desired.Height, Math.Min(60, available.Height), Math.Min(Math.Max(60, preferred), available.Height));
        if (Pack(metrics, width, height) != null) return new Size(width, height);
        int low = height, high = available.Height;
        while (low < high)
        {
            int middle = (low + high) / 2;
            if (Pack(metrics, width, middle) == null) low = middle + 1;
            else high = middle;
        }
        return new Size(width, low);
    }

    public static int NaturalHeight(GameHudMetric[] metrics, int width) => Pack(metrics, width, 10000)!.Height;

    private static LayoutResult? Pack(GameHudMetric[] metrics, int width, int height)
    {
        var groups = metrics.GroupBy(metric => metric.Section).Select(group => group.ToArray()).ToArray();
        int usable = Math.Max(1, width - MarginSize * 2);
        int maxBands = Math.Max(1, (usable + Gap) / (TileWidth + Gap));
        for (int bands = 1; bands <= maxBands; bands++)
        foreach (int tileHeight in RowHeights)
        {
            int bandWidth = Math.Max(1, (usable - (bands - 1) * Gap) / bands);
            int columns = Math.Max(1, (bandWidth + Gap) / (TileWidth + Gap));
            var cells = new List<Cell>(metrics.Length + groups.Length);
            int band = 0, y = HeaderSize, bottom = HeaderSize;
            foreach (var group in groups)
            {
                int index = 0;
                while (index < group.Length)
                {
                    int rows = (height - GripClearance - y - SectionSize) / tileHeight;
                    if (rows <= 0)
                    {
                        band++;
                        y = HeaderSize;
                        if (band >= bands || y + SectionSize + tileHeight + GripClearance > height) break;
                        continue;
                    }

                    int bandX = MarginSize + band * (bandWidth + Gap);
                    cells.Add(new(new Rectangle(bandX, y, bandWidth, SectionSize), group[0].Section, null));
                    y += SectionSize;
                    for (int row = 0; row < rows && index < group.Length; row++, y += tileHeight)
                    {
                        for (int column = 0; column < columns && index < group.Length; column++, index++)
                        {
                            int x = bandX + column * (bandWidth + Gap) / columns;
                            int right = bandX + (column + 1) * (bandWidth + Gap) / columns - Gap;
                            cells.Add(new(new Rectangle(x, y, Math.Max(1, right - x), tileHeight - 4), group[0].Section, group[index]));
                        }
                    }
                    bottom = Math.Max(bottom, y);
                    y += 4;
                }
                if (index < group.Length) break;
            }
            if (cells.Count(cell => cell.Metric != null) == metrics.Length)
                return new LayoutResult(cells.ToArray(), Math.Max(56, bottom + GripClearance));
        }
        return null;
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        _layout = null;
        base.OnSizeChanged(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        PaintHud(e.Graphics, layered: false);
    }

    internal void PaintHud(Graphics g, bool layered)
    {
        if (Width < 2 || Height < 2) return;
        Color background = HudWidgetConfig.ReadColor(_style.Background, Background);
        Color surface = PanelTheme.Mix(background, Color.White, .04f);
        Color labels = HudWidgetConfig.ReadColor(_style.Labels, Muted);
        int opacity = Math.Clamp(_style.BackgroundOpacity, 0, 100);
        int alpha = Math.Max(_editing ? 1 : 0, opacity * 255 / 100);
        using var backdrop = new SolidBrush(Color.FromArgb(alpha, background));
        if (layered) g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        else g.Clear(PanelTheme.Surface);
        g.FillRectangle(backdrop, ClientRectangle);
        using var separator = new Pen(_editing ? Color.FromArgb(95, 221, 196) : Frame);
        using var card = new SolidBrush(Color.FromArgb(alpha / 3, surface));
        g.DrawRectangle(separator, 0, 0, Width - 1, Height - 1);
        g.FillRectangle(card, 1, 1, Width - 2, HeaderSize - 3);
        string title = _editing ? "AJUSTAR HUD" : "MONITOR DE JOGO";
        DrawText(title, _title, Color.WhiteSmoke, new Rectangle(MarginSize, 3, Width - MarginSize * 2, 24));

        _layout ??= Pack(_metrics, Width, Height) ?? Pack(_metrics, Width, 10000);
        foreach (var cell in _layout!.Cells)
        {
            if (cell.Bounds.Top >= Height) break;
            var bounds = cell.Bounds;
            var color = _style.GroupColors?.GetValueOrDefault(cell.Section);
            Color accent = HudWidgetConfig.ReadColor(color, SectionColor(cell.Section));
            if (cell.Metric is not { } metric)
            {
                DrawText(cell.Section.ToUpperInvariant(), _label, accent, bounds);
                using var line = new Pen(Frame);
                g.DrawLine(line, bounds.Left, bounds.Bottom - 2, bounds.Right, bounds.Bottom - 2);
                continue;
            }

            g.FillRectangle(card, bounds);
            if (metric.Id == "fps") accent = HudWidgetConfig.ReadColor(_style.FpsHighlight, accent);
            DrawText(metric.Label, _label, labels, new Rectangle(bounds.X + 5, bounds.Y + 1, Math.Max(1, bounds.Width - 10), 13));
            int valueHeight = bounds.Height - 14;
            if (metric.Chart != null) PaintChart(g, Rectangle.Inflate(new Rectangle(bounds.X, bounds.Y + 14, bounds.Width, valueHeight - 1), -4, 0),
                _values == null ? [] : metric.Chart(_values), accent);
            else
                DrawText(_values == null ? "—" : metric.Read(_values) ?? "—", _value, accent,
                    new Rectangle(bounds.X + 5, bounds.Y + 14, Math.Max(1, bounds.Width - 10), valueHeight));
        }

        if (_editing)
        {
            var grip = ResizeGrip;
            using var brush = new SolidBrush(Color.FromArgb(63, 135, 126));
            g.FillPolygon(brush, new[] { new Point(Width - 2, grip.Top + 1), new Point(grip.Left + 1, Height - 2), new Point(Width - 2, Height - 2) });
            for (int step = 4; step <= 12; step += 4)
                g.DrawLine(separator, Width - 2 - step, Height - 3, Width - 3, Height - 2 - step);
        }

        void DrawText(string text, Font font, Color color, Rectangle bounds)
        {
            if (!layered) { TextRenderer.DrawText(g, text, font, bounds, color, SingleLine); return; }
            using var ink = new SolidBrush(color);
            using var format = new StringFormat { FormatFlags = StringFormatFlags.NoWrap,
                LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
            g.DrawString(text, font, ink, bounds, format);
        }
    }

    private static void PaintChart(Graphics graphics, Rectangle bounds, double?[] values, Color color)
    {
        if (bounds.Width <= 2 || bounds.Height <= 2) return;
        using var baseline = new Pen(Frame);
        graphics.DrawLine(baseline, bounds.Left, bounds.Bottom - 2, bounds.Right, bounds.Bottom - 2);
        var measured = values.OfType<double>().ToArray();
        if (measured.Length == 0) return;
        double max = Math.Max(1, measured.Max());
        using var line = new Pen(color, 1.75f);
        var smoothing = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        PointF? previous = null;
        float step = (bounds.Width - 2) / 59f;
        for (int i = 0; i < values.Length; i++)
        {
            if (values[i] is not double value) { previous = null; continue; }
            float x = bounds.Right - 1 - (values.Length - i - 1) * step;
            float y = bounds.Bottom - 2 - (float)(value / max * (bounds.Height - 4));
            var point = new PointF(x, y);
            if (previous is PointF start) graphics.DrawLine(line, start, point);
            else graphics.FillEllipse(line.Brush, x - 1, y - 1, 2, 2);
            previous = point;
        }
        graphics.SmoothingMode = smoothing;
    }

    internal static Color SectionColor(string section) => section switch
    {
        "Desempenho" => Color.FromArgb(136, 182, 255),
        "CPU" => Color.FromArgb(249, 194, 132),
        "RAM" => Color.FromArgb(210, 167, 248),
        GameHudMetrics.Accessory => Color.FromArgb(229, 207, 126),
        _ => Color.FromArgb(114, 224, 203)
    };

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _title.Dispose(); _label.Dispose(); _value.Dispose(); }
        base.Dispose(disposing);
    }
}
