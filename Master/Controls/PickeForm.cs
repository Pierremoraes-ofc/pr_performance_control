using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Master.Controls
{
    public class PickeForm : Form
    {
        private const int HOTKEY_ID = 9021;
        private const int MOD_ALT = 0x0001;
        private const int MOD_CONTROL = 0x0002;
        private const int MOD_SHIFT = 0x0004;
        private const int VK_X = 0x58;
        private const int WM_HOTKEY = 0x0312;

        private int _hotkeyMod = MOD_CONTROL;
        private Keys _hotkeyKey = Keys.X;
        private string _hotkeyString = "Ctrl + X";

        private const int WH_MOUSE_LL = 14;
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_RBUTTONDOWN = 0x0204;
        private const int WM_KEYDOWN = 0x0100;
        private const int VK_ESCAPE = 0x1B;

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, int fsModifiers, int vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll")]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string? lpModuleName);

        private delegate IntPtr LowLevelProc(int nCode, IntPtr wParam, IntPtr lParam);

        private LowLevelProc? _mouseHookProc;
        private IntPtr _mouseHook = IntPtr.Zero;
        private LowLevelProc? _keyHookProc;
        private IntPtr _keyHook = IntPtr.Zero;

        private PictureBox _picBox;
        private Panel _pnlInfo;
        private PictureBox _pnlColorSwatch;
        private Label _lblCoords;
        private Label _lblHotkey;
        private Label _lblHex;
        private Label _lblRgb;
        private System.Windows.Forms.Timer _timer;

        private Pen _crosshairPen = new Pen(Color.Red, 1);
        private Color _currentColor = Color.Black;

        public event Action<Color>? ColorPicked;
        public event Action? PickerCancelled;

        public PickeForm()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.ShowInTaskbar = false;
            this.TopMost = true;
            this.StartPosition = FormStartPosition.Manual;
            this.Size = new Size(164, 164);
            this.BackColor = Color.FromArgb(30, 30, 35);
            this.DoubleBuffered = true;

            _picBox = new PictureBox
            {
                Location = new Point(2, 2),
                Size = new Size(160, 100),
                BackColor = Color.Black,
                SizeMode = PictureBoxSizeMode.Normal
            };

            _pnlInfo = new Panel
            {
                Location = new Point(2, 104),
                Size = new Size(160, 58),
                BackColor = Color.FromArgb(40, 42, 50)
            };

            _pnlColorSwatch = new PictureBox
            {
                Location = new Point(6, 6),
                Size = new Size(30, 30),
                BackColor = Color.Black,
                BorderStyle = BorderStyle.FixedSingle
            };

            _lblCoords = new Label
            {
                Location = new Point(40, 4),
                Size = new Size(74, 14),
                Font = new Font("Segoe UI", 7F, FontStyle.Regular),
                ForeColor = Color.FromArgb(220, 225, 235),
                Text = "X: 0  Y: 0"
            };

            _lblHotkey = new Label
            {
                Location = new Point(114, 4),
                Size = new Size(44, 14),
                Font = new Font("Segoe UI", 7F, FontStyle.Bold),
                ForeColor = Color.FromArgb(90, 200, 255),
                Text = "Ctrl+X",
                TextAlign = ContentAlignment.TopRight
            };

            _lblHex = new Label
            {
                Location = new Point(40, 18),
                Size = new Size(116, 16),
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = Color.White,
                Text = "#000000"
            };

            _lblRgb = new Label
            {
                Location = new Point(4, 38),
                Size = new Size(152, 16),
                Font = new Font("Segoe UI", 6.8F, FontStyle.Regular),
                ForeColor = Color.FromArgb(180, 190, 205),
                Text = "RGB: 0, 0, 0"
            };

            _pnlInfo.Controls.Add(_pnlColorSwatch);
            _pnlInfo.Controls.Add(_lblCoords);
            _pnlInfo.Controls.Add(_lblHotkey);
            _pnlInfo.Controls.Add(_lblHex);
            _pnlInfo.Controls.Add(_lblRgb);

            this.Controls.Add(_picBox);
            this.Controls.Add(_pnlInfo);

            _timer = new System.Windows.Forms.Timer { Interval = 20 };
            _timer.Tick += Timer_Tick;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW
                cp.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
                return cp;
            }
        }

        public void Start()
        {
            string combo = Master.Services.JsonConfigService.Settings.HotkeyColorPicker;
            if (string.IsNullOrWhiteSpace(combo)) combo = "Ctrl + X";
            _hotkeyString = combo;

            int mod = 0;
            string[] parts = combo.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            string keyStr = parts[^1];

            for (int i = 0; i < parts.Length - 1; i++)
            {
                string p = parts[i].ToLowerInvariant();
                if (p.Contains("ctrl")) mod |= MOD_CONTROL;
                else if (p.Contains("alt")) mod |= MOD_ALT;
                else if (p.Contains("shift")) mod |= MOD_SHIFT;
            }

            if (Enum.TryParse<Keys>(keyStr, true, out var key))
            {
                _hotkeyMod = mod;
                _hotkeyKey = key;
            }
            else
            {
                _hotkeyMod = MOD_CONTROL;
                _hotkeyKey = Keys.X;
            }

            try
            {
                RegisterHotKey(this.Handle, HOTKEY_ID, _hotkeyMod, (int)_hotkeyKey);
            }
            catch { }

            _lblHotkey.Text = _hotkeyString;
            InstallHooks();
            this.Show();
            _timer.Start();
        }

        public void Stop()
        {
            _timer.Stop();
            UninstallHooks();

            try
            {
                UnregisterHotKey(this.Handle, HOTKEY_ID);
            }
            catch { }

            this.Hide();
        }

        private void InstallHooks()
        {
            if (_mouseHook == IntPtr.Zero)
            {
                _mouseHookProc = MouseHookCallback;
                using var curProc = System.Diagnostics.Process.GetCurrentProcess();
                using var curMod = curProc.MainModule;
                IntPtr hMod = GetModuleHandle(curMod?.ModuleName);
                _mouseHook = SetWindowsHookEx(WH_MOUSE_LL, _mouseHookProc, hMod, 0);
            }

            if (_keyHook == IntPtr.Zero)
            {
                _keyHookProc = KeyHookCallback;
                using var curProc = System.Diagnostics.Process.GetCurrentProcess();
                using var curMod = curProc.MainModule;
                IntPtr hMod = GetModuleHandle(curMod?.ModuleName);
                _keyHook = SetWindowsHookEx(WH_KEYBOARD_LL, _keyHookProc, hMod, 0);
            }
        }

        private void UninstallHooks()
        {
            if (_mouseHook != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_mouseHook);
                _mouseHook = IntPtr.Zero;
                _mouseHookProc = null;
            }
            if (_keyHook != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_keyHook);
                _keyHook = IntPtr.Zero;
                _keyHookProc = null;
            }
        }

        private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                if (msg == WM_RBUTTONDOWN)
                {
                    // Cancela no clique com botão direito
                    this.BeginInvoke(new Action(() => CancelCapture()));
                    return (IntPtr)1;
                }
            }
            return CallNextHookEx(_mouseHook, nCode, wParam, lParam);
        }

        private IntPtr KeyHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && wParam.ToInt32() == WM_KEYDOWN)
            {
                int vkCode = Marshal.ReadInt32(lParam);
                if (vkCode == VK_ESCAPE)
                {
                    this.BeginInvoke(new Action(() => CancelCapture()));
                    return (IntPtr)1;
                }

                bool matchMod = true;
                if ((_hotkeyMod & MOD_CONTROL) != 0 && (Control.ModifierKeys & Keys.Control) == 0) matchMod = false;
                if ((_hotkeyMod & MOD_ALT) != 0 && (Control.ModifierKeys & Keys.Alt) == 0) matchMod = false;
                if ((_hotkeyMod & MOD_SHIFT) != 0 && (Control.ModifierKeys & Keys.Shift) == 0) matchMod = false;

                if (vkCode == (int)_hotkeyKey && matchMod)
                {
                    this.BeginInvoke(new Action(() => ConfirmCapture()));
                    return (IntPtr)1;
                }
            }
            return CallNextHookEx(_keyHook, nCode, wParam, lParam);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HOTKEY_ID)
            {
                ConfirmCapture();
            }
        }

        private void ConfirmCapture()
        {
            Color c = _currentColor;
            ColorPicked?.Invoke(c);
        }

        private void CancelCapture()
        {
            Stop();
            PickerCancelled?.Invoke();
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            Point mousePos = Cursor.Position;
            Screen screen = Screen.FromPoint(mousePos);
            Rectangle bounds = screen.Bounds;

            // Posicionamento inteligente próximo ao cursor sem tapar a área sob mira
            int posX = mousePos.X + 22;
            int posY = mousePos.Y + 22;

            if (posX + this.Width > bounds.Right)
                posX = mousePos.X - this.Width - 15;

            if (posY + this.Height > bounds.Bottom)
                posY = mousePos.Y - this.Height - 15;

            this.Location = new Point(posX, posY);

            // Captura de tela ampliada
            int sampleW = 27; // Largura da amostragem em pixels
            int sampleH = 17; // Altura da amostragem em pixels

            try
            {
                using var sampleBmp = new Bitmap(sampleW, sampleH);
                using (var gSample = Graphics.FromImage(sampleBmp))
                {
                    gSample.CopyFromScreen(
                        mousePos.X - (sampleW / 2),
                        mousePos.Y - (sampleH / 2),
                        0, 0,
                        new Size(sampleW, sampleH)
                    );
                }

                _currentColor = sampleBmp.GetPixel(sampleW / 2, sampleH / 2);

                Bitmap displayBmp = new Bitmap(_picBox.Width, _picBox.Height);
                using (var g = Graphics.FromImage(displayBmp))
                {
                    g.InterpolationMode = InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.SmoothingMode = SmoothingMode.None;

                    // Desenha os pixels ampliados
                    g.DrawImage(sampleBmp, new Rectangle(0, 0, _picBox.Width, _picBox.Height));

                    // Linhas de mira (Crosshair)
                    int centerX = _picBox.Width / 2;
                    int centerY = _picBox.Height / 2;

                    g.DrawLine(_crosshairPen, 0, centerY, _picBox.Width, centerY);
                    g.DrawLine(_crosshairPen, centerX, 0, centerX, _picBox.Height);
                }

                var oldImg = _picBox.Image;
                _picBox.Image = displayBmp;
                oldImg?.Dispose();

                _pnlColorSwatch.BackColor = _currentColor;
                _lblCoords.Text = $"X: {mousePos.X} Y: {mousePos.Y}";
                _lblHex.Text = $"#{_currentColor.R:X2}{_currentColor.G:X2}{_currentColor.B:X2}";
                _lblRgb.Text = $"RGB: {_currentColor.R}, {_currentColor.G}, {_currentColor.B}";
            }
            catch { }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Stop();
                _crosshairPen?.Dispose();
                _picBox?.Image?.Dispose();
                _timer?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
