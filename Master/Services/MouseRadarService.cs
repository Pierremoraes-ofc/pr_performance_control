using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Master.Forms;

namespace Master.Services
{
    public static class MouseRadarService
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;

        private const int VK_CONTROL = 0x11;
        private const int VK_LCONTROL = 0xA2;
        private const int VK_RCONTROL = 0xA3;

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
        private static LowLevelKeyboardProc _proc = HookCallback;
        private static IntPtr _hookId = IntPtr.Zero;

        private static bool _ctrlDown = false;
        private static bool _otherKeyPressed = false;
        private static long _ctrlDownTime = 0;

        public static bool IsEnabled { get; set; } = true;
        public static bool IsRecordingActive { get; set; } = false;

        public static void Start()
        {
            if (_hookId == IntPtr.Zero)
            {
                _hookId = SetHook(_proc);
            }
        }

        public static void Stop()
        {
            if (_hookId != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_hookId);
                _hookId = IntPtr.Zero;
            }
        }

        private static IntPtr SetHook(LowLevelKeyboardProc proc)
        {
            using var curProcess = Process.GetCurrentProcess();
            using var curModule = curProcess.MainModule;
            if (curModule?.ModuleName != null)
            {
                return SetWindowsHookEx(WH_KEYBOARD_LL, proc, GetModuleHandle(curModule.ModuleName), 0);
            }
            return IntPtr.Zero;
        }

        private static IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && IsEnabled && IsRecordingActive)
            {
                int vkCode = Marshal.ReadInt32(lParam);
                int msg = wParam.ToInt32();

                bool isCtrl = (vkCode == VK_CONTROL || vkCode == VK_LCONTROL || vkCode == VK_RCONTROL);

                if (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN)
                {
                    if (isCtrl)
                    {
                        if (!_ctrlDown)
                        {
                            _ctrlDown = true;
                            _otherKeyPressed = false;
                            _ctrlDownTime = Stopwatch.GetTimestamp();
                        }
                    }
                    else if (_ctrlDown)
                    {
                        _otherKeyPressed = true;
                    }
                }
                else if (msg == WM_KEYUP || msg == WM_SYSKEYUP)
                {
                    if (isCtrl && _ctrlDown)
                    {
                        long elapsedMs = (Stopwatch.GetTimestamp() - _ctrlDownTime) * 1000 / Stopwatch.Frequency;
                        if (!_otherKeyPressed && elapsedMs < 500)
                        {
                            // Ctrl tap detected!
                            try
                            {
                                Point pt = Cursor.Position;
                                if (MasterForm.FormMaster != null && !MasterForm.FormMaster.IsDisposed)
                                {
                                    MasterForm.FormMaster.BeginInvoke((MethodInvoker)(() =>
                                    {
                                        MouseRadarOverlay.Trigger(pt, Master.biblioteca.borderColor);
                                    }));
                                }
                            }
                            catch { }
                        }
                        _ctrlDown = false;
                        _otherKeyPressed = false;
                    }
                }
            }

            return CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);
    }
}
