using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Master.Models;

namespace Master.Forms
{
    public class DesktopHudGlassBackdrop : Window
    {
        private readonly Border _rootBorder;
        private (int State, int Color)? _appliedAccent;
        private (System.Drawing.Size Size, HudPanelShape Shape, int Rotation, int Taper)? _appliedShape;

        [DllImport("user32.dll")]
        private static extern int SetWindowRgn(nint hwnd, nint region, bool redraw);
        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(nint handle);

        [DllImport("user32.dll")]
        internal static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);

        [DllImport("dwmapi.dll")]
        internal static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
        private static extern IntPtr GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
        private static extern IntPtr SetWindowLong(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll", SetLastError = true)]
        internal static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        internal static extern bool RedrawWindow(IntPtr hWnd, IntPtr lprcUpdate, IntPtr hrgnUpdate, uint flags);

        [StructLayout(LayoutKind.Sequential)]
        internal struct AccentPolicy
        {
            public int AccentState;
            public int AccentFlags;
            public int GradientColor; // AABBGGRR
            public int AnimationId;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct WindowCompositionAttributeData
        {
            public int Attribute;
            public IntPtr Data;
            public int SizeOfData;
        }

        public DesktopHudGlassBackdrop()
        {
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(1, 0, 0, 0));
            this.ShowActivated = false;
            this.ShowInTaskbar = false;
            this.Focusable = false;

            _rootBorder = new Border
            {
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(1, 0, 0, 0)),
                CornerRadius = new CornerRadius(0),
                ClipToBounds = true
            };
            this.Content = _rootBorder;
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero)
            {
                int exStyle = (int)GetWindowLong(hwnd, -20);
                // WS_EX_TRANSPARENT (0x20) | WS_EX_TOOLWINDOW (0x80) | WS_EX_NOACTIVATE (0x08000000)
                SetWindowLong(hwnd, -20, (IntPtr)((exStyle & ~0x00040000) | 0x00000020 | 0x00000080 | 0x08000000));
            }
        }

        public void UpdateGeometry(int x, int y, int w, int h, float cornerRadius)
        {
            if (w <= 0 || h <= 0) return;
            this.Left = x;
            this.Top = y;
            this.Width = w;
            this.Height = h;
            _rootBorder.CornerRadius = new CornerRadius(Math.Max(0, cornerRadius));
            _rootBorder.InvalidateVisual();
        }

        internal void ApplyShape(System.Drawing.Size size, HudPanelShape shape, int rotation, int taper)
        {
            var key = (size, shape, rotation, taper);
            if (_appliedShape == key || size.Width <= 0 || size.Height <= 0) return;
            var handle = new WindowInteropHelper(this).Handle;
            if (handle == 0) return;
            if (shape == HudPanelShape.Rectangle && rotation == 0)
            {
                if (_appliedShape is { Shape: not HudPanelShape.Rectangle } or { Rotation: not 0 })
                    SetWindowRgn(handle, 0, true);
                _appliedShape = key;
                return;
            }

            using var path = DesktopHudWidgetForm.CreatePanelShape(
                new System.Drawing.RectangleF(0, 0, size.Width, size.Height), shape, rotation, taper);
            using var region = new System.Drawing.Region(path);
            using var graphics = System.Drawing.Graphics.FromHwnd(handle);
            nint nativeRegion = region.GetHrgn(graphics);
            if (SetWindowRgn(handle, nativeRegion, true) != 0) _appliedShape = key;
            else DeleteObject(nativeRegion);
        }

        public void ApplyAccent(int accentState, int gradientColor)
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero || _appliedAccent == (accentState, gradientColor)) return;

            var policy = new AccentPolicy
            {
                AccentState = accentState,
                AccentFlags = (accentState == 3 || accentState == 4) ? 0 : 2,
                GradientColor = (accentState == 3 || accentState == 4) ? 0 : gradientColor,
                AnimationId = 0
            };
            int size = Marshal.SizeOf(policy);
            IntPtr ptr = Marshal.AllocHGlobal(size);
            try
            {
                Marshal.StructureToPtr(policy, ptr, false);
                var data = new WindowCompositionAttributeData
                {
                    Attribute = 19, // WCA_ACCENT_POLICY
                    SizeOfData = size,
                    Data = ptr
                };
                SetWindowCompositionAttribute(hwnd, ref data);
                _appliedAccent = (accentState, gradientColor);

                int backdrop = accentState switch { 4 => 3, 5 => 2, _ => 1 };
                DwmSetWindowAttribute(hwnd, 38, ref backdrop, sizeof(int));

                _rootBorder.InvalidateVisual();

                // Força o DWM a recompor o frame imediatamente sem depender de movimento do mouse!
                const uint SWP_NOSIZE = 0x0001;
                const uint SWP_NOMOVE = 0x0002;
                const uint SWP_NOZORDER = 0x0004;
                const uint SWP_NOACTIVATE = 0x0010;
                const uint SWP_FRAMECHANGED = 0x0020;
                SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
                RedrawWindow(hwnd, IntPtr.Zero, IntPtr.Zero, 0x0400 /* RDW_FRAME */ | 0x0001 /* RDW_INVALIDATE */ | 0x0100 /* RDW_UPDATENOW */);
            }
            catch { }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
        }
    }
}
