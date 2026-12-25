using System.Drawing.Drawing2D;
using System.Globalization;
using FontAwesome.Sharp;
using Master.Controls;
using Master.Models;
using Master.Services;
using Master.Services.Hardware;

namespace Master.Forms;

internal sealed partial class AuxiliaryTaskbarForm
{
    private async Task ShowHardware(Control anchor, AuxiliaryTaskbarItem item)
    {
        int request = _menuRequest;
        var panel = MenuPanel(item.Name, _config.MenuHeight);
        var accent = ReadableColor(_accent, panel.BackColor);
        var ink = ReadableColor(_ink, panel.BackColor);
        panel.ForeColor = ink;
        panel.Controls[0].ForeColor = accent;
        var scroll = PopupScroll(panel);
        var details = new TaskbarHardwareDetails(item.Value);
        var canvas = new HardwareRows(scroll, panel.BackColor, ink, accent, ReadColor(item.ChartColor, _accent),
            _config.MenuChartLineWidth, details.Group) { Dock = DockStyle.Fill };
        scroll.Content.Controls.Add(canvas);
        panel.Controls.Add(scroll);
        bool technical = false;
        SystemInfoSnapshot? snapshot = null;
        var sections = details.Read(snapshot);
        if (details.Group != TaskbarHardwareGroup.Sensor)
        {
            var tabs = new TableLayoutPanel { Dock = DockStyle.Top, Height = 38, ColumnCount = 2, RowCount = 1 };
            tabs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            tabs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            var graphs = Mode("Gráficos", IconChar.ChartLine);
            var specs = Mode("Dados técnicos", IconChar.List);
            graphs.Click += (_, _) => SelectMode(false);
            specs.Click += (_, _) => SelectMode(true);
            if (_config.OpenMenusOnHover)
            {
                graphs.MouseEnter += (_, _) => SelectMode(false);
                specs.MouseEnter += (_, _) => SelectMode(true);
            }
            tabs.Controls.Add(graphs, 0, 0);
            tabs.Controls.Add(specs, 1, 0);
            panel.Controls.Add(tabs);
            tabs.BringToFront();
            UpdateTabs();

            IconButton Mode(string text, IconChar icon)
            {
                var button = new IconButton
                {
                    Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat, Text = text, AutoEllipsis = true,
                    IconChar = icon, IconSize = 15, TextImageRelation = TextImageRelation.ImageBeforeText, Cursor = Cursors.Hand
                };
                button.FlatAppearance.BorderSize = 0;
                return button;
            }

            void SelectMode(bool mode)
            {
                if (technical == mode) return;
                technical = mode;
                UpdateTabs();
                Render();
                scroll.SetOffset(0);
            }

            void UpdateTabs()
            {
                Mark(graphs, !technical);
                Mark(specs, technical);
            }
            void Mark(IconButton button, bool active)
            {
                button.BackColor = active ? Blend(panel.BackColor, accent, .16f) : panel.BackColor;
                button.ForeColor = button.IconColor = ReadableColor(active ? accent : ink, button.BackColor);
                button.FlatAppearance.MouseOverBackColor = Blend(panel.BackColor, accent, .14f);
            }
        }
        scroll.BringToFront();
        var timer = new System.Windows.Forms.Timer { Interval = 1750 };
        canvas.Disposed += (_, _) => timer.Dispose();
        timer.Tick += (_, _) => Refresh();
        Render();
        ShowPopup(anchor, panel);
        if (canvas.IsDisposed) return;
        timer.Start();
        if (details.Group == TaskbarHardwareGroup.Sensor) return;
        try
        {
            snapshot = await SystemInfoService.GetSnapshotAsync();
            if (!canvas.IsDisposed && !IsDisposed && request == _menuRequest)
                Refresh();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Auxiliary taskbar] {ex}");
        }

        void Refresh()
        {
            sections = details.Read(snapshot);
            Render();
        }

        void Render()
        {
            if (!technical)
            {
                canvas.SetSections(sections.Where(section => section.Metrics.Length > 0 || section.Specs.Length == 0)
                    .Select(section => section with { Specs = [] }).ToArray());
                return;
            }
            var specs = sections.Where(section => section.Specs.Length > 0)
                .Select(section => section with { Metrics = [] }).ToArray();
            canvas.SetSections(specs.Length == 0
                ? [new(snapshot == null ? "Carregando dados técnicos…" : "Dados técnicos indisponíveis", [], [])]
                : specs);
        }
    }

    private static Color ReadableColor(Color preferred, Color surface)
    {
        double background = Luminance(surface);
        if (Ratio(preferred) >= 4.5) return preferred;
        Color fallback = Ratio(Color.White) >= Ratio(Color.Black) ? Color.White : Color.Black;
        for (int step = 1; step < 16; step++)
        {
            Color candidate = Blend(preferred, fallback, step / 16f);
            if (Ratio(candidate) >= 4.5) return candidate;
        }
        return fallback;

        double Ratio(Color color)
        {
            double foreground = Luminance(color);
            return (Math.Max(foreground, background) + .05) / (Math.Min(foreground, background) + .05);
        }
        static double Luminance(Color color) => .2126 * Linear(color.R) + .7152 * Linear(color.G) + .0722 * Linear(color.B);
        static double Linear(byte channel)
        {
            double fraction = channel / 255d;
            return fraction <= .04045 ? fraction / 12.92 : Math.Pow((fraction + .055) / 1.055, 2.4);
        }
    }

    private sealed class HardwareRows : Control
    {
        private const TextFormatFlags TextFlags = TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter;
        private readonly ThemedScrollPanel _scroll;
        private readonly Color _accent;
        private readonly Color _cardColor, _plotColor, _readingColor;
        private readonly int _lineWidth;
        private readonly Bitmap _icon;
        private TaskbarHardwareSection[] _sections = [];
        private int RowHeight => Math.Max(25, Font.Height + 9);
        private const int PlotHeight = 44;
        private int ChartHeight => RowHeight + PlotHeight + 9;

        internal HardwareRows(ThemedScrollPanel scroll, Color background, Color ink, Color accent, Color plotColor, int lineWidth,
            TaskbarHardwareGroup group)
        {
            _scroll = scroll;
            _accent = accent;
            _cardColor = Blend(background, ink, .06f);
            _plotColor = ReadableColor(plotColor, _cardColor);
            _readingColor = ReadableColor(accent, _cardColor);
            _lineWidth = Math.Clamp(lineWidth, 1, 6);
            BackColor = background;
            ForeColor = ink;
            _icon = (group switch
            {
                TaskbarHardwareGroup.Fans => IconChar.Fan,
                TaskbarHardwareGroup.Cpu => IconChar.Microchip,
                TaskbarHardwareGroup.Gpu => IconChar.Desktop,
                _ => IconChar.ChartBar
            }).ToBitmap(accent, 15);
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            FontChanged += (_, _) => Measure();
            SizeChanged += (_, _) => Measure();
            AccessibleName = "Dados técnicos e gráficos de sensores";
        }

        internal void SetSections(TaskbarHardwareSection[] sections)
        {
            _sections = sections;
            // Exclude unsupported metadata from the layout while keeping detected metrics visible.
            Measure();
            Invalidate();
        }

        private void Measure()
        {
            if (Width <= 1) return;
            int height = 5;
            foreach (var section in _sections)
            {
                height += RowHeight + 8 + section.Metrics.Length * (ChartHeight + 5);
                foreach (var entry in section.Specs.Where(HasValue)) height += SpecHeight(entry.Value);
            }
            if (_scroll.Content.Height != height) _scroll.Content.Height = height;
        }

        private static bool HasValue((string Label, string Value) row) => !string.IsNullOrWhiteSpace(row.Value) &&
            !string.Equals(row.Value, "N/A", StringComparison.OrdinalIgnoreCase);

        private int LabelWidth => Math.Max(68, Math.Min(135, (int)(Width * .40)));
        private int SpecHeight(string value) => Math.Max(RowHeight,
            TextRenderer.MeasureText(value, Font, new Size(Math.Max(1, Width - LabelWidth - 24), 0),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + 6);

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var heading = new Font(Font, FontStyle.Bold);
            using var card = new SolidBrush(_cardColor);
            using var divider = new Pen(Blend(BackColor, ForeColor, .16f));
            using var trace = new Pen(_plotColor, _lineWidth) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            using var dot = new SolidBrush(_plotColor);
            int y = 4;
            int width = Math.Max(1, Width - 12);
            Color muted = Blend(BackColor, ForeColor, .74f);
            foreach (var section in _sections)
            {
                if (e.ClipRectangle.IntersectsWith(new Rectangle(0, y, Width, RowHeight)))
                {
                    e.Graphics.DrawImageUnscaled(_icon, 7, y + (RowHeight - _icon.Height) / 2);
                    TextRenderer.DrawText(e.Graphics, section.Title, heading, new Rectangle(29, y, Math.Max(1, Width - 38), RowHeight),
                        _accent, TextFlags | TextFormatFlags.SingleLine);
                }
                y += RowHeight;
                foreach (var metric in section.Metrics)
                {
                    var box = new Rectangle(5, y, width, ChartHeight);
                    if (e.ClipRectangle.IntersectsWith(box)) DrawChart(e.Graphics, box, metric, muted, card, trace, dot, divider);
                    y += ChartHeight + 5;
                }
                foreach (var info in section.Specs.Where(HasValue))
                {
                    int height = SpecHeight(info.Value);
                    if (e.ClipRectangle.IntersectsWith(new Rectangle(0, y, Width, height)))
                    {
                        var label = new Rectangle(9, y + 3, LabelWidth, height - 5);
                        TextRenderer.DrawText(e.Graphics, info.Label, Font, label, muted, TextFlags | TextFormatFlags.SingleLine);
                        var value = new Rectangle(LabelWidth + 12, y + 3, Math.Max(1, Width - LabelWidth - 24), height - 5);
                        TextRenderer.DrawText(e.Graphics, info.Value, Font, value, ForeColor, TextFlags | TextFormatFlags.WordBreak);
                        e.Graphics.DrawLine(divider, 8, y + height - 1, Width - 10, y + height - 1);
                    }
                    y += height;
                }
                y += 8;
            }
        }

        private void DrawChart(Graphics graphics, Rectangle box, TaskbarMetric metric, Color muted, Brush card, Pen trace, Brush dot, Pen divider)
        {
            graphics.FillRectangle(card, box);
            var name = new Rectangle(box.Left + 8, box.Top, Math.Max(1, box.Width * 2 / 3 - 7), RowHeight);
            var value = new Rectangle(name.Right, name.Top, Math.Max(1, box.Right - name.Right - 8), RowHeight);
            string reading = metric.Value is double sample ? Format(sample, metric.Unit) : "-";
            TextRenderer.DrawText(graphics, metric.Name, Font, name, ForeColor, TextFlags | TextFormatFlags.SingleLine);
            TextRenderer.DrawText(graphics, reading, Font, value, _readingColor, TextFlags | TextFormatFlags.Right | TextFormatFlags.SingleLine);
            var plot = new Rectangle(box.Left + 8, box.Top + RowHeight, Math.Max(1, box.Width - 16), PlotHeight);
            graphics.DrawLine(divider, plot.Left, plot.Bottom, plot.Right, plot.Bottom);
            float[] history = metric.History;
            float[] available = history.Where(float.IsFinite).ToArray();
            if (available.Length == 0 && metric.Value is double current && double.IsFinite(current))
                history = available = [(float)current];
            if (available.Length == 0)
            {
                TextRenderer.DrawText(graphics, "Sensor indisponível", Font, plot, muted, TextFlags | TextFormatFlags.SingleLine);
                return;
            }
            float min = Math.Min(0, available.Min());
            float max = metric.Scale > 0 ? metric.Scale : Math.Max(1, available.Max() * 1.12f);
            float inset = _lineWidth / 2f + 2;
            float plotWidth = Math.Max(1, plot.Width - inset * 2);
            float plotHeight = plot.Height - inset * 2;
            var old = graphics.SmoothingMode;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            PointF? previous = null;
            for (int i = 0; i < history.Length; i++)
            {
                if (!float.IsFinite(history[i])) { previous = null; continue; }
                float x = history.Length == 1 ? plot.Right - inset : plot.Left + inset + plotWidth * i / (history.Length - 1);
                float y = plot.Bottom - inset - plotHeight * Math.Clamp((history[i] - min) / (max - min), 0, 1);
                if (previous is PointF point) graphics.DrawLine(trace, point, new PointF(x, y));
                else
                {
                    float radius = Math.Max(1.25f, _lineWidth / 2f);
                    graphics.FillEllipse(dot, x - radius, y - radius, radius * 2, radius * 2);
                }
                previous = new PointF(x, y);
            }
            graphics.SmoothingMode = old;
        }


        private static string Format(double reading, string unit) =>
            $"{reading.ToString(unit is "MHz" or "RPM" ? "0" : "0.#", CultureInfo.CurrentCulture)}{(unit == "%" ? "" : " ")}{unit}";

        protected override void Dispose(bool disposing)
        {
            if (disposing) _icon.Dispose();
            base.Dispose(disposing);
        }
    }
}
