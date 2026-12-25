using System.Runtime.InteropServices;
using System.Text;
using Master.Forms;

namespace Master.Services;

internal static class DesktopWidgetVisibility
{
    private static readonly System.Windows.Forms.Timer Timer = new() { Interval = 200 };
    private static readonly HashSet<Form> Promoted = new();
    private static bool _desktopActive;

    static DesktopWidgetVisibility() => Timer.Tick += (_, _) => Update();

    internal static void SetEnabled(bool enabled)
    {
        if (enabled)
        {
            Timer.Start();
            Update();
        }
        else
        {
            Timer.Stop();
            RestoreLayers();
        }
    }

    private static void Update()
    {
        nint foreground = GetForegroundWindow();
        if (!IsDesktop(foreground) && !(_desktopActive &&
            (foreground == 0 || IsWidgetOrOwnedWindow(foreground))))
        {
            RestoreLayers();
            return;
        }

        _desktopActive = true;
        Promoted.RemoveWhere(form => form.IsDisposed);
        var forms = Application.OpenForms.Cast<Form>()
            .Where(form => form.Visible && form.IsHandleCreated &&
                (form is DesktopHudWidgetForm or AuxiliaryTaskbarForm)).ToArray();

        var order = DesktopHudManager.GetWidgetLayers().Select((widget, index) => (widget.Id, index))
            .ToDictionary(item => item.Id, item => item.index);
        foreach (var form in forms.OrderByDescending(form => form is DesktopHudWidgetForm widget
            ? order.GetValueOrDefault(widget.Config.Id, int.MaxValue) : -1))
        {
            bool minimized = IsIconic(form.Handle);
            bool hidden = !IsWindowVisible(form.Handle);
            if (minimized || hidden) ShowWindow(form.Handle, 4); // SW_SHOWNOACTIVATE
            bool isTopmost = (GetWindowLong(form.Handle, -20) & 0x8) != 0;
            if (Promoted.Add(form) || minimized || hidden || !isTopmost)
            {
                if (form is DesktopHudWidgetForm widget) widget.SetDesktopLayer(true);
                else if (form is AuxiliaryTaskbarForm bar) bar.SetDesktopLayer(true);
            }
        }
    }

    private static void RestoreLayers()
    {
        if (!_desktopActive) return;
        _desktopActive = false;
        foreach (var form in Promoted)
        {
            if (form.IsDisposed) continue;
            if (form is DesktopHudWidgetForm widget) widget.SetDesktopLayer(false);
            else if (form is AuxiliaryTaskbarForm bar) bar.SetDesktopLayer(false);
        }
        Promoted.Clear();
        DesktopHudManager.ApplyWidgetLayers();
    }

    private static bool IsWidgetOrOwnedWindow(nint foreground)
    {
        var form = Control.FromHandle(GetAncestor(foreground, 2)) as Form;
        for (; form != null; form = form.Owner)
            if (form is DesktopHudWidgetForm or AuxiliaryTaskbarForm) return true;
        return false;
    }

    private static bool IsDesktop(nint foreground)
    {
        if (foreground == 0) return false;
        nint shell = GetShellWindow();
        if (foreground == shell && shell != 0) return true;
        if (shell == 0) return false;
        GetWindowThreadProcessId(shell, out uint shellPid);
        GetWindowThreadProcessId(foreground, out uint foregroundPid);
        if (shellPid != foregroundPid) return false;
        var name = new StringBuilder(64);
        GetClassName(foreground, name, name.Capacity);
        return name.ToString() is "Progman" or "WorkerW" or "SHELLDLL_DefView";
    }

    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern nint GetShellWindow();
    [DllImport("user32.dll")] private static extern nint GetAncestor(nint window, uint flags);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint window, out uint process);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(nint window, StringBuilder name, int size);
    [DllImport("user32.dll")] private static extern bool IsIconic(nint window);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint window);
    [DllImport("user32.dll")] private static extern bool ShowWindow(nint window, int command);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowLong(nint window, int index);
}
