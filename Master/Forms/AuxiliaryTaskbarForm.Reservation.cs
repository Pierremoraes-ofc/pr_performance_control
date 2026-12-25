using System.Runtime.InteropServices;
using Master.Models;

namespace Master.Forms;

internal sealed partial class AuxiliaryTaskbarForm
{
    private const uint AbmNew = 0, AbmRemove = 1, AbmQueryPos = 2, AbmSetPos = 3;
    private const uint AbmActivate = 6, AbmWindowPosChanged = 9;
    private const int AbnPosChanged = 1, AbnFullScreenApp = 2;
    private const int WmActivate = 0x0006, WmWindowPosChanged = 0x0047, WmDisplayChange = 0x007e;
    private static readonly uint ReservationMessage = RegisterWindowMessage("PRPerformance.AuxiliaryTaskbar.AppBar");
    private static readonly uint TaskbarCreatedMessage = RegisterWindowMessage("TaskbarCreated");
    private nint _reservedWindow;
    private string? _registeredMonitor;
    private Rectangle _reservedBand;
    private Rectangle _reservedMonitor;
    private ShortcutBarEdge _reservedEdge;
    private int _reservedThickness;
    private bool _reservationNeedsLayout = true;
    private bool _reservationRefreshQueued;
    private bool _reserveFullScreen;

    private bool TryReserveArea(Screen screen, out Rectangle area)
    {
        area = Rectangle.Empty;
        if (!_config.ReserveWorkArea || !Visible || !IsHandleCreated || ReservationMessage == 0)
        {
            ReleaseReservation();
            return false;
        }
        if (_reservedWindow != 0 && _registeredMonitor != screen.DeviceName) ReleaseReservation();
        if (_reservedWindow == 0)
        {
            if (Screen.FromHandle(Handle).DeviceName != screen.DeviceName)
            {
                _popup?.Close();
                Bounds = CalculateBounds(_config, screen.WorkingArea);
            }
            var registration = BarData(Handle);
            registration.Callback = ReservationMessage;
            if (SHAppBarMessage(AbmNew, ref registration) == 0) return false;
            _reservedWindow = Handle;
            _registeredMonitor = screen.DeviceName;
            _reservationNeedsLayout = true;
        }

        var monitor = screen.Bounds;
        var edge = _config.Edge;
        int thickness = Math.Clamp(_config.Thickness, 28, 220);
        if (!_reservationNeedsLayout && _reservedMonitor == monitor && _reservedEdge == edge &&
            _reservedThickness == thickness && !_reservedBand.IsEmpty)
        {
            area = _reservedBand;
            return true;
        }

        var data = BarData(_reservedWindow);
        data.Edge = edge switch
        {
            ShortcutBarEdge.Left => 0, ShortcutBarEdge.Top => 1, ShortcutBarEdge.Right => 2, _ => 3
        };
        // Use monitor bounds because the working area already excludes registered appbars, including our own.
        data.Rect = NativeRect.From(FitReservation(edge, monitor, monitor, thickness));
        if (SHAppBarMessage(AbmQueryPos, ref data) == 0) return ReservationFailed();
        Rectangle offered = FitReservation(edge, data.Rect.ToRectangle(), monitor, thickness);
        if (offered.IsEmpty) return ReservationFailed();
        if (offered != _reservedBand || _reservedEdge != edge || _reservedMonitor != monitor)
        {
            data.Rect = NativeRect.From(offered);
            if (SHAppBarMessage(AbmSetPos, ref data) == 0) return ReservationFailed();
            offered = data.Rect.ToRectangle();
            if (offered.IsEmpty || offered.Width <= 0 || offered.Height <= 0) return ReservationFailed();
        }
        _reservedBand = area = offered;
        _reservedEdge = edge;
        _reservedMonitor = monitor;
        _reservedThickness = thickness;
        _reservationNeedsLayout = false;
        return true;
    }

    private bool ReservationFailed()
    {
        ReleaseReservation();
        return false;
    }

    internal static Rectangle FitReservation(ShortcutBarEdge edge, Rectangle offer, Rectangle monitor, int thickness)
    {
        if (monitor.Width <= 0 || monitor.Height <= 0) return Rectangle.Empty;
        // The shell can move just the anchored side, leaving an inverted rectangle on the cross axis.
        int left = Math.Max(monitor.Left, offer.Left), right = Math.Min(monitor.Right, offer.Right);
        int top = Math.Max(monitor.Top, offer.Top), bottom = Math.Min(monitor.Bottom, offer.Bottom);
        int w = Math.Min(Math.Max(1, thickness), monitor.Width);
        int h = Math.Min(Math.Max(1, thickness), monitor.Height);
        var band = edge switch
        {
            ShortcutBarEdge.Left => new Rectangle(left, top, Math.Min(w, monitor.Right - left), bottom - top),
            ShortcutBarEdge.Right => Rectangle.FromLTRB(Math.Max(monitor.Left, right - w), top, right, bottom),
            ShortcutBarEdge.Bottom => Rectangle.FromLTRB(left, Math.Max(monitor.Top, bottom - h), right, bottom),
            _ => new Rectangle(left, top, right - left, Math.Min(h, monitor.Bottom - top))
        };
        return band.Width > 0 && band.Height > 0 ? band : Rectangle.Empty;
    }

    private void QueueReservationLayout()
    {
        _reservationNeedsLayout = true;
        if (_reservationRefreshQueued || Disposing || IsDisposed || !IsHandleCreated) return;
        _reservationRefreshQueued = true;
        BeginInvoke(() =>
        {
            _reservationRefreshQueued = false;
            if (!IsDisposed && !Disposing && Visible) RefreshPlacement();
        });
    }

    private void ReleaseReservation()
    {
        if (_reservedWindow == 0) return;
        var data = BarData(_reservedWindow);
        _reservedWindow = 0;
        _registeredMonitor = null;
        _reservedBand = Rectangle.Empty;
        _reservationNeedsLayout = true;
        SHAppBarMessage(AbmRemove, ref data);
        if (_reserveFullScreen && !Disposing && !IsDisposed)
        {
            _reserveFullScreen = false;
            TopMost = _config.TopMost;
        }
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!Disposing && !IsDisposed && _config != null && _visualTimer != null)
        {
            UpdateVisualSubscriptions();
            SyncGlassBackdrop();
            if (Visible) RefreshValues();
        }
        if (Visible) return;
        ReleaseReservation();
        if (!Disposing && _hoverTimer != null)
        {
            ResetMenuHover();
            _popup?.Close();
        }
    }

    protected override void DestroyHandle()
    {
        ReleaseReservation();
        _reservationRefreshQueued = false;
        base.DestroyHandle();
    }

    protected override void WndProc(ref Message message)
    {
        if (ReservationMessage != 0 && message.Msg == ReservationMessage && _reservedWindow != 0)
        {
            switch ((int)message.WParam)
            {
                case AbnPosChanged:
                    QueueReservationLayout();
                    break;
                case AbnFullScreenApp:
                    _reserveFullScreen = message.LParam != 0;
                    if (_reserveFullScreen) _popup?.Close();
                    TopMost = _config.TopMost && !_reserveFullScreen;
                    if (_reserveFullScreen) SetWindowPos(_reservedWindow, 1, 0, 0, 0, 0, 0x13); // HWND_BOTTOM, no move, resize or activation.
                    UpdateVisualSubscriptions();
                    SyncGlassBackdrop();
                    break;
            }
            return;
        }
        else if (TaskbarCreatedMessage != 0 && message.Msg == TaskbarCreatedMessage)
        {
            _reservedWindow = 0;
            _registeredMonitor = null;
            _reservedBand = Rectangle.Empty;
            _reserveFullScreen = false;
            if (_config != null) TopMost = _config.TopMost;
            QueueReservationLayout();
        }
        else if (message.Msg == WmDisplayChange) QueueReservationLayout();

        base.WndProc(ref message);
        if (_reservedWindow == 0) return;
        var data = BarData(_reservedWindow);
        if (message.Msg == WmActivate)
        {
            data.Param = ((long)message.WParam & 0xffff) == 0 ? 0 : 1;
            SHAppBarMessage(AbmActivate, ref data);
        }
        else if (message.Msg == WmWindowPosChanged)
        {
            SHAppBarMessage(AbmWindowPosChanged, ref data);
        }
    }

    private static AppBarData BarData(nint handle) => new() { Size = (uint)Marshal.SizeOf<AppBarData>(), Window = handle };

    [StructLayout(LayoutKind.Sequential)]
    private struct AppBarData
    {
        public uint Size;
        public nint Window;
        public uint Callback, Edge;
        public NativeRect Rect;
        public nint Param;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left, Top, Right, Bottom;
        public static NativeRect From(Rectangle value) => new() { Left = value.Left, Top = value.Top, Right = value.Right, Bottom = value.Bottom };
        public readonly Rectangle ToRectangle() => Rectangle.FromLTRB(Left, Top, Right, Bottom);
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern uint RegisterWindowMessage(string name);

    [DllImport("shell32.dll")]
    private static extern nuint SHAppBarMessage(uint message, ref AppBarData data);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
}
