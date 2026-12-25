using System.Runtime.InteropServices;
using Master.Controls;
using Master.Models;

namespace Master.Forms;

internal sealed class GameMonitorOverlay : Form
{
    private const int ExStyle = -20, NoActivate = 0x08000000, ToolWindow = 0x80, Layered = 0x80000, Transparent = 0x20;
    private readonly GameHudGrid _grid = new() { Dock = DockStyle.Fill };
    private readonly GameHudSettings _settings;
    private Rectangle _gameArea;
    private GameHudMetric[] _metrics = [];
    private GameHudValues? _values;
    private IntPtr _editTarget;
    private Point _pointerStart;
    private Rectangle _dragStart;
    private bool _dragging, _resizing, _layoutDirty = true;
    private bool _cursorShown;

    public bool Editing { get; private set; }
    public event Action? LayoutSaved;
    public event Action<bool>? EditingChanged;

    public GameMonitorOverlay(GameHudSettings settings)
    {
        _settings = settings;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.None;
        Controls.Add(_grid);
        _grid.SetAppearance(settings.Appearance);
        _grid.SizeChanged += (_, _) => PaintLayer();
        _grid.MouseDown += StartDrag;
        _grid.MouseMove += Drag;
        _grid.MouseUp += (_, _) => FinishDrag();
        _grid.MouseCaptureChanged += (_, _) => { if (!_grid.Capture) FinishDrag(); };
        Deactivate += (_, _) => EndEdit(restoreTarget: false);
    }

    protected override bool ShowWithoutActivation => !Editing;

    protected override CreateParams CreateParams
    {
        get
        {
            var parameters = base.CreateParams;
            parameters.ExStyle |= ToolWindow | Layered;
            if (!Editing) parameters.ExStyle |= NoActivate | Transparent;
            return parameters;
        }
    }

    public void Render(Rectangle? bounds, GameHudValues? values, GameHudMetric[] metrics)
    {
        bool changed = !ReferenceEquals(_values, values);
        _values = values;
        if (!ReferenceEquals(_metrics, metrics)) { _metrics = metrics; _layoutDirty = true; changed = true; }
        if (bounds is { } game)
        {
            var area = Rectangle.Intersect(game, Screen.FromRectangle(game).Bounds);
            if (area != _gameArea) { _gameArea = area; _layoutDirty = true; }
        }
        if ((!bounds.HasValue && !Editing) || _gameArea.Width < 80 || _gameArea.Height < 60 || metrics.Length == 0)
        {
            HideOverlay();
            return;
        }

        if (_layoutDirty && !_dragging)
        {
            int width = _settings.Left.HasValue || metrics.Length > 2 ? _settings.Width : Math.Min(_settings.Width, metrics.Length * 112 + 32);
            var desired = new Size(width, _settings.Height);
            var size = GameHudGrid.Fit(metrics, desired, _gameArea.Size);
            var location = new Point(_gameArea.Left + (_settings.Left ?? _gameArea.Width - size.Width - 10),
                _gameArea.Top + (_settings.Top ?? 10));
            Bounds = Contain(location, size);
            _layoutDirty = false;
        }
        _grid.UpdateContent(values, metrics, Editing);
        if (!Visible) { Show(); changed = true; }
        if (changed) PaintLayer();
    }

    internal void ApplyAppearance(GameHudAppearance appearance)
    {
        _grid.SetAppearance(appearance);
        PaintLayer();
    }

    private void PaintLayer()
    {
        if (!Visible || !IsHandleCreated || _grid.Width < 2 || _grid.Height < 2) return;
        using var bitmap = new Bitmap(_grid.Width, _grid.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using (var graphics = Graphics.FromImage(bitmap)) _grid.PaintHud(graphics, layered: true);
        DesktopHudWidgetForm.SetLayeredBitmap(Handle, Location, bitmap);
    }

    public void ToggleEdit(IntPtr gameWindow)
    {
        if (Editing) { EndEdit(restoreTarget: true); return; }
        if (!Visible || gameWindow == IntPtr.Zero) return;

        _editTarget = gameWindow;
        Editing = true;
        ChangeInputStyle();
        _grid.UpdateContent(_values, _metrics, true);
        PaintLayer();
        Activate();
        if (GetForegroundWindow() != Handle) SetForegroundWindow(Handle);
        Cursor.Clip = Rectangle.Empty;
        Cursor.Show();
        _cursorShown = true;
        EditingChanged?.Invoke(true);
    }

    public void HideOverlay()
    {
        EndEdit(restoreTarget: false);
        if (Visible) Hide();
    }

    private void EndEdit(bool restoreTarget)
    {
        if (!Editing) return;
        FinishDrag();
        bool returnFocus = restoreTarget && GetForegroundWindow() == Handle && _editTarget != IntPtr.Zero;
        Editing = false;
        if (_cursorShown) { Cursor.Hide(); _cursorShown = false; }
        ChangeInputStyle();
        _grid.UpdateContent(_values, _metrics, false);
        PaintLayer();
        _grid.Cursor = Cursors.Default;
        EditingChanged?.Invoke(false);
        if (returnFocus) SetForegroundWindow(_editTarget);
        _editTarget = IntPtr.Zero;
    }

    private void ChangeInputStyle()
    {
        if (!IsHandleCreated) return;
        int styles = GetWindowLongW(Handle, ExStyle);
        SetWindowLongW(Handle, ExStyle, Editing ? styles & ~(NoActivate | Transparent) : styles | NoActivate | Transparent);
        const uint frameChanged = 0x20, noActivate = 0x10, noZOrder = 4, noMove = 2, noSize = 1;
        SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, frameChanged | noActivate | noZOrder | noMove | noSize);
    }

    private void StartDrag(object? sender, MouseEventArgs e)
    {
        if (!Editing || e.Button != MouseButtons.Left) return;
        _resizing = _grid.ResizeGrip.Contains(e.Location);
        _dragging = true;
        _pointerStart = Cursor.Position;
        _dragStart = Bounds;
        _grid.Capture = true;
    }

    private void Drag(object? sender, MouseEventArgs e)
    {
        if (!Editing) return;
        _grid.Cursor = (_dragging ? _resizing : _grid.ResizeGrip.Contains(e.Location)) ? Cursors.SizeNWSE : Cursors.SizeAll;
        if (!_dragging) return;
        var pointer = Cursor.Position;
        int dx = pointer.X - _pointerStart.X, dy = pointer.Y - _pointerStart.Y;
        if (_resizing)
        {
            var size = GameHudGrid.Fit(_metrics, new Size(_dragStart.Width + dx, _dragStart.Height + dy), _gameArea.Size);
            Bounds = Contain(_dragStart.Location, size);
        }
        else Location = Contain(new Point(_dragStart.Left + dx, _dragStart.Top + dy), Size).Location;
    }

    private void FinishDrag()
    {
        if (!_dragging) return;
        _dragging = false;
        _grid.Capture = false;
        _settings.Left = Left - _gameArea.Left;
        _settings.Top = Top - _gameArea.Top;
        if (_resizing) { _settings.Width = Width; _settings.Height = Height; }
        LayoutSaved?.Invoke();
    }

    private Rectangle Contain(Point position, Size size) => new(
        Math.Clamp(position.X, _gameArea.Left, Math.Max(_gameArea.Left, _gameArea.Right - size.Width)),
        Math.Clamp(position.Y, _gameArea.Top, Math.Max(_gameArea.Top, _gameArea.Bottom - size.Height)), size.Width, size.Height);

    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] private static extern int GetWindowLongW(IntPtr window, int index);
    [DllImport("user32.dll")] private static extern int SetWindowLongW(IntPtr window, int index, int value);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
}
