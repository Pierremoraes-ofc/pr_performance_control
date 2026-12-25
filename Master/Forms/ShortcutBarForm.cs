using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using Master.Controls;
using Master.Models;
using Master.Services;

namespace Master.Forms;

internal sealed class ShortcutBarForm : DesktopHudWidgetForm
{
    private const int PaddingSize = 8;
    private const int ArrowSize = 23;
    private readonly bool _preview;
    private readonly List<Bitmap?> _icons = new();
    private readonly List<(string Target, string? Image)> _iconKeys = new();
    private readonly ToolTip? _tip;
    private ShortcutBarConfig _bar;
    private Rectangle _workArea;
    private Rectangle _surface;
    private Size _canvas;
    private int _first;
    private int _hover = -1;
    private readonly Dictionary<int, float> _zoom = new();
    private readonly System.Windows.Forms.Timer? _zoomTimer;

    public ShortcutBarForm(ShortcutBarConfig bar, HudWidgetConfig? previewStyle = null)
        : base(previewStyle ?? bar.Appearance, isPreview: previewStyle != null, isInteractiveOverlay: true)
    {
        _bar = bar;
        _preview = previewStyle != null;
        LoadIcons();
        if (_preview) return;
        ControlBox = false;
        AutoScaleMode = AutoScaleMode.None;
        _zoomTimer = new System.Windows.Forms.Timer { Interval = 16 };
        _zoomTimer.Tick += (_, _) => AnimateIcons();
        _tip = new ToolTip { ShowAlways = true, InitialDelay = 400 };
        var menu = new ContextMenuStrip();
        menu.Items.Add("Configurar barra de atalhos", null, (_, _) => OpenSettings());
        menu.Opening += (_, _) => DarkMenuRenderer.ApplyTheme(menu, PanelTheme.IsDark);
        ContextMenuStrip = menu;
    }

    internal void LoadIcons()
    {
        var keys = _bar.Items.Select(item => (item.Target, item.IconPng));
        if (_iconKeys.SequenceEqual(keys)) return;
        foreach (var icon in _icons) icon?.Dispose();
        _icons.Clear();
        _iconKeys.Clear();
        _iconKeys.AddRange(keys);
        _icons.AddRange(_bar.Items.Select(item => ShortcutTargets.LoadIcon(item)));
    }

    public void RefreshBar(ShortcutBarConfig bar)
    {
        _bar = bar;
        Text = bar.Name;
        LoadIcons();
        UpdateHover(-1);
        _zoomTimer?.Stop();
        _zoom.Clear();
        _workArea = Rectangle.Empty;
        RefreshPlacement();
        if (Visible && Bounds.Contains(Cursor.Position))
            UpdateHover(ItemAt(PointToClient(Cursor.Position)));
    }

    public void RefreshPlacement()
    {
        var monitor = Screen.AllScreens.FirstOrDefault(screen => screen.DeviceName == _bar.Monitor)
            ?? Screen.PrimaryScreen ?? Screen.FromPoint(Point.Empty);
        Rectangle workArea = monitor.WorkingArea;
        if (workArea == _workArea) return;
        _workArea = workArea;
        ApplyConfig(_bar.Appearance, LayoutCanvas(workArea));
    }

    internal static Rectangle CalculateBounds(ShortcutBarConfig bar, Rectangle area)
    {
        int margin = Math.Clamp(bar.Margin, 0, Math.Max(0, (Math.Min(area.Width, area.Height) - 60) / 2));
        int iconSize = Math.Clamp(bar.IconSize, 24, 72);
        int available = (bar.Vertical ? area.Height : area.Width) - margin * 2;
        int expanded = bar.MagnifyOutsideBar ? iconSize : ExpandedIconSize(bar, iconSize);
        int slot = Math.Max(iconSize + 18, expanded + 6);
        int length = (int)Math.Min(available, Math.Max(1, bar.Items.Count) * (long)slot + 2 * PaddingSize);
        int depth = Math.Min((bar.Vertical ? area.Width : area.Height) - margin * 2, Math.Max(iconSize + 30, expanded + 10));
        length = Math.Max(1, length);
        depth = Math.Max(1, depth);
        int Align(int start, int span, int size) => bar.Alignment switch
        {
            ShortcutBarAlignment.Start => start + margin,
            ShortcutBarAlignment.End => start + span - size - margin,
            _ => start + (span - size) / 2
        };

        return bar.Edge switch
        {
            ShortcutBarEdge.Top => new Rectangle(Align(area.Left, area.Width, length), area.Top + margin, length, depth),
            ShortcutBarEdge.Left => new Rectangle(area.Left + margin, Align(area.Top, area.Height, length), depth, length),
            ShortcutBarEdge.Right => new Rectangle(area.Right - depth - margin, Align(area.Top, area.Height, length), depth, length),
            _ => new Rectangle(Align(area.Left, area.Width, length), area.Bottom - depth - margin, length, depth)
        };
    }

    private static int ExpandedIconSize(ShortcutBarConfig bar, int iconSize) =>
        iconSize + (int)Math.Ceiling(iconSize * bar.IconMagnification);

    internal Rectangle LayoutCanvas(Rectangle workArea)
    {
        var surface = CalculateBounds(_bar, workArea);
        var canvas = surface;
        if (_bar.MagnifyOutsideBar && _bar.IconMagnification > 0 && _bar.Items.Count > 0)
        {
            int icon = Math.Clamp(_bar.IconSize, 24, 72);
            int expanded = ExpandedIconSize(_bar, icon);
            int inward = expanded - icon + 2;
            int ends = Math.Max(0, (expanded - icon - 18 + 1) / 2 - PaddingSize + 2);
            canvas = _bar.Edge switch
            {
                ShortcutBarEdge.Top => Rectangle.FromLTRB(surface.Left - ends, surface.Top, surface.Right + ends, surface.Bottom + inward),
                ShortcutBarEdge.Left => Rectangle.FromLTRB(surface.Left, surface.Top - ends, surface.Right + inward, surface.Bottom + ends),
                ShortcutBarEdge.Right => Rectangle.FromLTRB(surface.Left - inward, surface.Top - ends, surface.Right, surface.Bottom + ends),
                _ => Rectangle.FromLTRB(surface.Left - ends, surface.Top - inward, surface.Right + ends, surface.Bottom)
            };
            canvas.Intersect(workArea);
        }

        _surface = new Rectangle(surface.X - canvas.X, surface.Y - canvas.Y, surface.Width, surface.Height);
        _canvas = canvas.Size;
        return canvas;
    }

    protected override Rectangle GetWidgetSurfaceBounds(int width, int height) =>
        _surface.IsEmpty ? base.GetWidgetSurfaceBounds(width, height) : _surface;

    private (int Count, int Start, int Slot, bool Overflow) GetSlots(int axis, int cross)
    {
        int iconSize = Math.Clamp(_bar.IconSize, 24, 72);
        int expanded = _bar.MagnifyOutsideBar ? iconSize : ExpandedIconSize(_bar, iconSize);
        int slot = Math.Max(16, Math.Min(Math.Max(iconSize + 18, expanded + 6), cross - 4));
        int size = Math.Max(1, (axis - 2 * PaddingSize) / slot);
        bool overflow = size < _bar.Items.Count;
        if (overflow)
            size = Math.Max(1, (axis - 2 * ArrowSize - 2 * PaddingSize) / slot);
        int count = Math.Min(size, _bar.Items.Count);
        return (count, (axis - count * slot) / 2, slot, overflow);
    }

    protected override void RenderOverlayContent(Graphics graphics, int width, int height)
    {
        int axis = _bar.Vertical ? height : width;
        int cross = _bar.Vertical ? width : height;
        var (count, start, slot, overflow) = GetSlots(axis, cross);
        _first = Math.Clamp(_first, 0, _bar.Items.Count - count);
        if (count == 0)
        {
            using var text = new SolidBrush(ApplyTextGlow(Config.GetTitleColor()));
            using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            graphics.DrawString("+", SystemFonts.MessageBoxFont!, text, new RectangleF(0, 0, width, height), format);
            return;
        }

        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        for (int i = 0; i < count; i++)
        {
            int index = _first + i;
            if (index != _hover) DrawSlot(i, index, false);
        }

        int activeSlot = _hover - _first;
        if (activeSlot >= 0 && activeSlot < count)
            DrawSlot(activeSlot, _hover, true);

        void DrawSlot(int offset, int index, bool hovered)
        {
            var rect = IconBounds(index, start + (offset + .5f) * slot, slot, cross);
            if (rect.Width <= 0) return;

            if (hovered)
            {
                var badge = RectangleF.Inflate(rect, 1, 1);
                using var shape = CreateRoundedRectanglePath(badge, 8, 8, 8, 8);
                using var glow = new SolidBrush(ChartColor(Config.GetElementColor(HudColorRole.ShortcutHover, Color.FromArgb(65, 155, 207, 135))));
                graphics.FillPath(glow, shape);
            }
            DrawIcon(graphics, rect, index);
        }

        if (overflow)
        {
            DrawArrow(graphics, ArrowSize / 2, cross / 2, false, _first > 0);
            DrawArrow(graphics, axis - ArrowSize / 2, cross / 2, true, _first + count < _bar.Items.Count);
        }
    }

    private RectangleF IconBounds(int index, float center, int slot, int cross)
    {
        float normal = Math.Min(Math.Clamp(_bar.IconSize, 24, 72), Math.Min(slot - 5, cross - 6));
        float magnification = _bar.IconMagnification;
        float zoom = Math.Min(magnification, _zoom.GetValueOrDefault(index));
        float size = normal * (1 + zoom);
        float crossStart = (cross - size) / 2;
        if (_bar.MagnifyOutsideBar && zoom > 0)
        {
            float inset = (cross - normal) / 2;
            float travel = (size - normal) / 2 + inset * (zoom / magnification);
            bool positive = _bar.Edge is ShortcutBarEdge.Top or ShortcutBarEdge.Left;
            crossStart += positive ? travel : -travel;
        }
        else
        {
            size = Math.Min(Math.Min(slot - 2, cross - 5), size);
            crossStart = (cross - size) / 2;
        }

        float axisStart = center - size / 2;
        if (_bar.MagnifyOutsideBar && !_canvas.IsEmpty)
        {
            int before = _bar.Vertical ? _surface.Y : _surface.X;
            int length = _bar.Vertical ? _canvas.Height : _canvas.Width;
            axisStart = Math.Clamp(axisStart, -before, Math.Max(-before, length - before - size));
        }
        return _bar.Vertical ? new(crossStart, axisStart, size, size) : new(axisStart, crossStart, size, size);
    }

    private void DrawIcon(Graphics graphics, RectangleF rect, int index)
    {
        if (_icons[index] is Bitmap icon)
        {
            float scale = Math.Min(rect.Width / icon.Width, rect.Height / icon.Height);
            int width = Math.Max(1, (int)Math.Round(icon.Width * scale));
            int height = Math.Max(1, (int)Math.Round(icon.Height * scale));
            var location = new Rectangle((int)Math.Round(rect.X + (rect.Width - width) / 2),
                (int)Math.Round(rect.Y + (rect.Height - height) / 2), width, height);
            float alpha = ChartColor(Color.White).A / 255f;
            if (alpha >= 1)
                graphics.DrawImage(icon, location);
            else
            {
                using var attributes = new ImageAttributes();
                attributes.SetColorMatrix(new ColorMatrix { Matrix33 = alpha });
                graphics.DrawImage(icon, location, 0, 0, icon.Width, icon.Height, GraphicsUnit.Pixel, attributes);
            }
            return;
        }

        var placeholder = RectangleF.Inflate(rect, -rect.Width * .22f, -rect.Height * .22f);
        using var pen = new Pen(ChartColor(Config.GetElementColor(HudColorRole.ShortcutIcon, Color.WhiteSmoke)), 1.65f);
        if (ShortcutTargets.IsWebAddress(_bar.Items[index].Target))
        {
            graphics.DrawEllipse(pen, placeholder);
            var meridian = RectangleF.Inflate(placeholder, -placeholder.Width * .28f, 0);
            graphics.DrawEllipse(pen, meridian);
            graphics.DrawLine(pen, placeholder.Left, placeholder.Y + placeholder.Height / 2,
                placeholder.Right, placeholder.Y + placeholder.Height / 2);
        }
        else
        {
            graphics.DrawRectangle(pen, placeholder.X, placeholder.Y, placeholder.Width, placeholder.Height);
            graphics.DrawLine(pen, placeholder.Left, placeholder.Y + 5, placeholder.Right, placeholder.Y + 5);
        }
    }

    private void DrawArrow(Graphics graphics, int axis, int cross, bool next, bool enabled)
    {
        int direction = next ? 1 : -1;
        using var pen = new Pen(ApplyTextGlow(Config.GetElementColor(HudColorRole.ShortcutIcon,
            Color.FromArgb(enabled ? 230 : 80, Color.WhiteSmoke))), 1.7f);
        Point ToPoint(int a, int b) => _bar.Vertical ? new Point(b, a) : new Point(a, b);
        graphics.DrawLines(pen, new[] { ToPoint(axis - direction * 2, cross - 4), ToPoint(axis + direction * 2, cross),
            ToPoint(axis - direction * 2, cross + 4) });
    }

    private int ItemAt(Point point)
    {
        Rectangle surface = GetWidgetSurfaceBounds(Width, Height);
        point.Offset(-surface.X, -surface.Y);
        int axis = _bar.Vertical ? point.Y : point.X;
        int cross = _bar.Vertical ? surface.Width : surface.Height;
        var (count, start, slot, _) = GetSlots(_bar.Vertical ? surface.Height : surface.Width, cross);
        int first = Math.Clamp(_first, 0, _bar.Items.Count - count);
        if (axis >= start && axis < start + count * slot && point.X >= 0 && point.Y >= 0 &&
            point.X < surface.Width && point.Y < surface.Height)
            return first + (axis - start) / slot;

        int active = _hover - first;
        if (_bar.MagnifyOutsideBar && active >= 0 && active < count &&
            IconBounds(_hover, start + (active + .5f) * slot, slot, cross).Contains(point))
            return _hover;

        return -1;
    }

    internal void UpdatePreviewHover(Point point)
    {
        _hover = _canvas.IsEmpty ? -1 : ItemAt(point);
        _zoom.Clear();
        if (_hover < 0) return;
        for (int index = Math.Max(0, _hover - 1); index <= Math.Min(_bar.Items.Count - 1, _hover + 1); index++)
            _zoom[index] = index == _hover ? _bar.IconMagnification : _bar.IconMagnification * (7f / 22f);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_preview) return;
        UpdateHover(ItemAt(e.Location));
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        UpdateHover(-1);
    }

    private void UpdateHover(int index)
    {
        if (_hover == index) return;
        _hover = index;
        _tip?.SetToolTip(this, index >= 0 ? _bar.Items[index].Name : "");
        Cursor = index >= 0 || _bar.Items.Count == 0 ? Cursors.Hand : Cursors.Default;
        if (_bar.MagnifyIcons && _zoomTimer != null) _zoomTimer.Start();
        Invalidate();
    }

    private void AnimateIcons()
    {
        bool animating = false;
        var affected = _zoom.Keys.ToHashSet();
        float magnification = _bar.IconMagnification;
        if (_hover >= 0 && magnification > 0)
            for (int i = Math.Max(0, _hover - 1); i <= Math.Min(_bar.Items.Count - 1, _hover + 1); i++)
                affected.Add(i);

        foreach (int index in affected)
        {
            float desired = _hover < 0 ? 0 : index == _hover ? magnification
                : Math.Abs(index - _hover) == 1 ? magnification * (7f / 22f) : 0;
            float change = desired - _zoom.GetValueOrDefault(index);
            if (Math.Abs(change) <= .008f)
            {
                if (desired == 0) _zoom.Remove(index);
                else _zoom[index] = desired;
                continue;
            }
            _zoom[index] = desired - change * .72f;
            animating = true;
        }

        Invalidate();
        if (!animating) _zoomTimer?.Stop();
    }

    private void OpenSettings()
    {
        MasterForm.FormMaster?.RestaurarForm();
        biblioteca._formSystem?.MenuSelect(SistemaMenu.DesktopShortcuts, "Área de Trabalho - Tarefas e atalhos");
        biblioteca._formSystem?.SelectShortcutBar(_bar.Id);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        ScrollIcons(-Math.Sign(e.Delta));
    }

    private void ScrollIcons(int change)
    {
        Rectangle surface = GetWidgetSurfaceBounds(Width, Height);
        var (count, _, _, _) = GetSlots(_bar.Vertical ? surface.Height : surface.Width, _bar.Vertical ? surface.Width : surface.Height);
        _first = Math.Clamp(_first + change, 0, _bar.Items.Count - count);
        UpdateHover(-1);
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button != MouseButtons.Left) return;
        if (_bar.Items.Count == 0)
        {
            OpenSettings();
            return;
        }

        int index = ItemAt(e.Location);
        if (index >= 0)
        {
            try { ShortcutTargets.Open(_bar.Items[index].Target); }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or System.IO.IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(this, ex.Message, "Não foi possível abrir o atalho", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            return;
        }

        Rectangle surface = GetWidgetSurfaceBounds(Width, Height);
        if (!surface.Contains(e.Location)) return;
        int axis = _bar.Vertical ? e.Y - surface.Y : e.X - surface.X;
        int length = _bar.Vertical ? surface.Height : surface.Width;
        if (axis < ArrowSize) ScrollIcons(-1);
        else if (axis >= length - ArrowSize) ScrollIcons(1);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _zoomTimer?.Dispose();
            _tip?.Dispose();
            ContextMenuStrip?.Dispose();
            foreach (var icon in _icons) icon?.Dispose();
        }
        base.Dispose(disposing);
    }
}
