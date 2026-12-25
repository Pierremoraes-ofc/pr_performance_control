using System.Runtime.InteropServices;
using Master.Models;
using Master.Services;
using Kind = Master.Models.AuxiliaryTaskbarItemKind;

namespace Master.Forms;

internal sealed partial class AuxiliaryTaskbarForm
{
    private const int InitialHoverDelay = 1000;
    private const int NeighborHoverDelay = 220;
    private const int PreviewExitDelay = 350;
    private readonly System.Windows.Forms.Timer _hoverTimer = new() { Interval = 40 };
    private TaskbarButton? _hoverCandidate;
    private Control? _openingPreview;
    private Control? _popupAnchor;
    private long _hoverEnteredAt;
    private long? _previewLeftAt;
    private bool _hoverOffered;
    private bool _popupFromHover;

    private static bool HasPreview(AuxiliaryTaskbarItem item) =>
        AuxiliaryTaskbarCatalog.Display(item) is not (AuxiliaryTaskbarDisplay.MediaControls or AuxiliaryTaskbarDisplay.AudioWave) && item.Kind switch
        {
            Kind.Start or Kind.Shortcut or Kind.AudioWave => false,
            Kind.WindowsControl => WindowsCardActions.Describe(item.Action).Interaction == CardInteraction.Slider,
            _ => true
        };

    private void BeginMenuTracking()
    {
        if (_config.OpenMenusOnHover && Visible && !_context.Visible && !_hoverTimer.Enabled)
            _hoverTimer.Start();
    }

    private void ResetMenuHover()
    {
        _hoverTimer.Stop();
        _hoverCandidate = null;
        _hoverOffered = false;
        _previewLeftAt = null;
        CancelPendingPreview();
    }

    private void CancelPendingPreview()
    {
        if (_openingPreview == null) return;
        _openingPreview = null;
        _menuRequest++;
    }

    private void TrackMenuHover()
    {
        if (!_config.OpenMenusOnHover || !Visible || _context.Visible || _reserveFullScreen)
        {
            if (_popupFromHover) _popup?.Close();
            ResetMenuHover();
            return;
        }

        Point pointer = Cursor.Position;
        var (item, button) = HoveredItem(pointer);
        AdvanceMenuHover(item, button, pointer, Environment.TickCount64);
    }

    private void AdvanceMenuHover(AuxiliaryTaskbarItem? item, TaskbarButton? button, Point pointer, long now)
    {
        if (button != _hoverCandidate)
        {
            _hoverCandidate = button;
            _hoverEnteredAt = now;
            _hoverOffered = false;
            if (_openingPreview != button) CancelPendingPreview();
        }

        if (item != null && button != null)
        {
            _previewLeftAt = null;
            bool menuOpen = _popup is { Visible: true };
            if (!_hoverOffered && button != _popupAnchor && now - _hoverEnteredAt >= HoverDelay(menuOpen))
            {
                _hoverOffered = true;
                _ = ActivateItem(item, button, preview: true);
            }
            return;
        }

        if (_popup is not { Visible: true })
        {
            if (_openingPreview == null) ResetMenuHover();
            return;
        }
        if (!_popupFromHover) return;
        if (Rectangle.Inflate(_popup.Bounds, 5, 5).Contains(pointer) ||
            _popup.IsHandleCreated && GetAncestor(GetCapture(), 2) == _popup.Handle)
        {
            _previewLeftAt = null;
            return;
        }
        _previewLeftAt ??= now;
        if (now - _previewLeftAt >= PreviewExitDelay)
        {
            _popup.Close();
            ResetMenuHover();
        }
    }

    internal static int HoverDelay(bool menuOpen) => menuOpen ? NeighborHoverDelay : InitialHoverDelay;

    private (AuxiliaryTaskbarItem? Item, TaskbarButton? Button) HoveredItem(Point pointer)
    {
        if (!IsHandleCreated || !_strip.IsHandleCreated ||
            !_strip.RectangleToScreen(_strip.ClientRectangle).Contains(pointer) ||
            GetAncestor(WindowFromPoint(pointer), 2) != Handle) return (null, null); // GA_ROOT

        var child = _strip.GetChildAtPoint(_strip.PointToClient(pointer), GetChildAtPointSkip.Invisible);
        foreach (var (item, button) in _items)
            if (child == button && HasPreview(item)) return (item, button);
        return (null, null);
    }

    private async Task ActivateItem(AuxiliaryTaskbarItem item, TaskbarButton button, bool preview)
    {
        if (IsDisposed || button.IsDisposed || preview && !HasPreview(item)) return;
        int request = ++_menuRequest;
        _openingPreview = preview ? button : null;
        if (!preview)
        {
            _hoverOffered = true;
            _hoverCandidate = button;
            bool toggleClosed = _popupAnchor == button && !_popupFromHover && _popup is { Visible: true };
            _popup?.Close();
            if (toggleClosed) return;
        }

        try { await OpenItem(item, button, request); }
        catch (Exception ex) when (WindowsCardActions.IsWindowsError(ex) || ex is Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
        {
            if (preview)
                System.Diagnostics.Debug.WriteLine($"[Auxiliary taskbar hover] {ex}");
            else if (!IsDisposed)
                MessageBox.Show(this, ex.Message, item.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            if (request == _menuRequest && _openingPreview == button) _openingPreview = null;
        }
    }

    private sealed class PreviewDropDown : ToolStripDropDown
    {
        public PreviewDropDown() => AutoClose = false;

        protected override CreateParams CreateParams
        {
            get
            {
                var parameters = base.CreateParams;
                parameters.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
                return parameters;
            }
        }
    }

    [DllImport("user32.dll")]
    private static extern nint WindowFromPoint(Point point);

    [DllImport("user32.dll")]
    private static extern nint GetAncestor(nint window, uint flags);

    [DllImport("user32.dll")]
    private static extern nint GetCapture();
}
