using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using FontAwesome.Sharp;
using Master.Services;

namespace Master.Forms
{
    public partial class StopForm : Form
    {
        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, int fsModifiers, int vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private const int MOD_ALT = 0x0001;
        private const int MOD_CONTROL = 0x0002;
        private const int MOD_SHIFT = 0x0004;

        private const int HOTKEY_ID_STOP = 9001;
        private const int HOTKEY_ID_PAUSE = 9002;
        private const int HOTKEY_ID_MUTE = 9003;
        private const int WM_HOTKEY = 0x0312;

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HT_CAPTION = 0x2;

        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        private DateTime startTime;
        private TimeSpan pausedDuration = TimeSpan.Zero;
        private DateTime? pauseStartTime = null;

        private System.Windows.Forms.Timer mainTimer;
        private System.Windows.Forms.Timer blinkTimer;

        private PictureBox picLogo;
        private IconPictureBox picStatusDot;
        private Label lblStatus;
        private Label timeLabel;

        private IconButton btnPause;
        private IconButton btnStop;
        private IconButton btnMute;
        private IconButton btnMinimize;

        private IconPictureBox micIcon;
        private ProgressBar volumeBar;

        public bool IsPaused { get; private set; } = false;
        public bool IsMuted { get; private set; } = false;

        public Action? OnStopRequested;
        public Action<bool>? OnPauseToggled;
        public Action<bool>? OnMuteToggled;

        public StopForm(DateTime startTime, bool darkMode, string videoStr, string audioStr)
        {
            this.startTime = startTime;

            this.SuspendLayout();

            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.Manual;
            this.TopMost = true;
            this.ShowInTaskbar = false;
            this.Size = new Size(420, 62);
            this.BackColor = darkMode ? Color.FromArgb(24, 26, 32) : Color.FromArgb(235, 238, 242);
            this.ForeColor = darkMode ? Color.White : Color.FromArgb(20, 20, 20);

            // Center at bottom center of primary screen
            var screen = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1920, 1080);
            this.Location = new Point(screen.Left + (screen.Width - 420) / 2, screen.Bottom - 80);

            // 1. Logo
            picLogo = new PictureBox
            {
                Location = new Point(8, 16),
                Size = new Size(30, 30),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent,
                Cursor = Cursors.SizeAll
            };
            LoadLogo();
            picLogo.MouseDown += StopForm_MouseDown;

            // 2. Status Dot & Label
            picStatusDot = new IconPictureBox
            {
                Location = new Point(44, 21),
                Size = new Size(18, 18),
                IconChar = IconChar.Circle,
                IconSize = 14,
                IconColor = Color.Red,
                BackColor = Color.Transparent,
                SizeMode = PictureBoxSizeMode.CenterImage,
                Cursor = Cursors.SizeAll
            };
            picStatusDot.MouseDown += StopForm_MouseDown;

            lblStatus = new Label
            {
                Location = new Point(64, 14),
                Size = new Size(46, 16),
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                ForeColor = Color.Red,
                Text = "REC",
                Cursor = Cursors.SizeAll
            };
            lblStatus.MouseDown += StopForm_MouseDown;

            timeLabel = new Label
            {
                Location = new Point(60, 30),
                AutoSize = true,
                Font = new Font("Consolas", 12F, FontStyle.Bold),
                ForeColor = darkMode ? Color.White : Color.Black,
                Text = "00:00:00",
                Cursor = Cursors.SizeAll
            };
            timeLabel.MouseDown += StopForm_MouseDown;

            // 3. Audio Meter & Mic Icon
            micIcon = new IconPictureBox
            {
                Location = new Point(164, 21),
                Size = new Size(20, 20),
                IconChar = IconChar.Microphone,
                IconSize = 16,
                IconColor = Color.FromArgb(0, 200, 120),
                BackColor = Color.Transparent,
                SizeMode = PictureBoxSizeMode.CenterImage,
                Cursor = Cursors.Hand
            };
            micIcon.Click += (s, e) => ToggleMute();

            volumeBar = new ProgressBar
            {
                Location = new Point(188, 26),
                Size = new Size(40, 10),
                Maximum = 100,
                Value = 0
            };

            // 4. Action Buttons (Pause, Stop, Mute, Minimize)
            btnPause = new IconButton
            {
                Location = new Point(234, 16),
                Size = new Size(42, 30),
                FlatStyle = FlatStyle.Flat,
                IconChar = IconChar.Pause,
                IconSize = 15,
                IconColor = Color.FromArgb(240, 180, 0),
                Cursor = Cursors.Hand
            };
            btnPause.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 80);
            btnPause.Click += (s, e) => TogglePause();

            btnStop = new IconButton
            {
                Location = new Point(282, 16),
                Size = new Size(42, 30),
                FlatStyle = FlatStyle.Flat,
                IconChar = IconChar.Square,
                IconSize = 15,
                IconColor = Color.Red,
                Cursor = Cursors.Hand
            };
            btnStop.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 80);
            btnStop.Click += (s, e) => RequestStop();

            btnMute = new IconButton
            {
                Location = new Point(330, 16),
                Size = new Size(42, 30),
                FlatStyle = FlatStyle.Flat,
                IconChar = IconChar.Microphone,
                IconSize = 15,
                IconColor = Color.White,
                Cursor = Cursors.Hand
            };
            btnMute.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 80);
            btnMute.Click += (s, e) => ToggleMute();

            btnMinimize = new IconButton
            {
                Location = new Point(386, 6),
                Size = new Size(26, 20),
                FlatStyle = FlatStyle.Flat,
                IconChar = IconChar.Minus,
                IconSize = 12,
                IconColor = Color.Gray,
                Cursor = Cursors.Hand
            };
            btnMinimize.FlatAppearance.BorderSize = 0;
            btnMinimize.Click += (s, e) => this.WindowState = FormWindowState.Minimized;

            // Timers
            mainTimer = new System.Windows.Forms.Timer { Interval = 500 };
            mainTimer.Tick += MainTimer_Tick;

            blinkTimer = new System.Windows.Forms.Timer { Interval = 600 };
            blinkTimer.Tick += (s, e) =>
            {
                if (!IsPaused)
                {
                    picStatusDot.Visible = !picStatusDot.Visible;
                }
                else
                {
                    picStatusDot.Visible = true;
                }
            };

            this.Controls.Add(picLogo);
            this.Controls.Add(picStatusDot);
            this.Controls.Add(lblStatus);
            this.Controls.Add(timeLabel);
            this.Controls.Add(micIcon);
            this.Controls.Add(volumeBar);
            this.Controls.Add(btnPause);
            this.Controls.Add(btnStop);
            this.Controls.Add(btnMute);
            this.Controls.Add(btnMinimize);

            this.MouseDown += StopForm_MouseDown;
            this.FormClosing += StopForm_FormClosing;
            this.Load += StopForm_Load;

            this.ResumeLayout(false);
        }

        private void LoadLogo()
        {
            try
            {
                string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "app.ico");
                if (File.Exists(iconPath))
                {
                    using var ico = new System.Drawing.Icon(iconPath, 32, 32);
                    picLogo.Image = ico.ToBitmap();
                    return;
                }

                string pngPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "logo_white.png");
                if (File.Exists(pngPath))
                {
                    picLogo.Image = Image.FromFile(pngPath);
                }
            }
            catch { }
        }

        private void MainTimer_Tick(object? sender, EventArgs e)
        {
            if (IsPaused) return;

            TimeSpan elapsed = DateTime.Now - this.startTime - this.pausedDuration;
            if (elapsed < TimeSpan.Zero) elapsed = TimeSpan.Zero;
            timeLabel.Text = string.Format("{0:00}:{1:00}:{2:00}", (int)elapsed.TotalHours, elapsed.Minutes, elapsed.Seconds);
        }

        public void TogglePause()
        {
            IsPaused = !IsPaused;
            if (IsPaused)
            {
                pauseStartTime = DateTime.Now;
                lblStatus.Text = "PAUSA";
                lblStatus.ForeColor = Color.FromArgb(240, 180, 0);
                picStatusDot.IconColor = Color.FromArgb(240, 180, 0);
                btnPause.IconChar = IconChar.Play;
                btnPause.IconColor = Color.FromArgb(0, 200, 100);
            }
            else
            {
                if (pauseStartTime.HasValue)
                {
                    pausedDuration += (DateTime.Now - pauseStartTime.Value);
                    pauseStartTime = null;
                }
                lblStatus.Text = "REC";
                lblStatus.ForeColor = Color.Red;
                picStatusDot.IconColor = Color.Red;
                btnPause.IconChar = IconChar.Pause;
                btnPause.IconColor = Color.FromArgb(240, 180, 0);
            }

            OnPauseToggled?.Invoke(IsPaused);
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            if (IsMuted)
            {
                micIcon.IconChar = IconChar.MicrophoneSlash;
                micIcon.IconColor = Color.Red;
                btnMute.IconChar = IconChar.MicrophoneSlash;
                btnMute.IconColor = Color.Red;
                volumeBar.Value = 0;
            }
            else
            {
                micIcon.IconChar = IconChar.Microphone;
                micIcon.IconColor = Color.FromArgb(0, 200, 120);
                btnMute.IconChar = IconChar.Microphone;
                btnMute.IconColor = Color.White;
            }

            OnMuteToggled?.Invoke(IsMuted);
        }

        public void UpdateVolumeBar(int volume)
        {
            try
            {
                if (this.IsDisposed || !this.IsHandleCreated || IsMuted) return;
                this.BeginInvoke((MethodInvoker)(() =>
                {
                    if (volume < 0) volume = 0;
                    if (volume > 100) volume = 100;
                    volumeBar.Value = volume;

                    // Voice activity visual pulse
                    if (volume > 5)
                    {
                        micIcon.IconColor = Color.FromArgb(0, 255, 100);
                    }
                    else
                    {
                        micIcon.IconColor = Color.FromArgb(0, 180, 120);
                    }
                }));
            }
            catch { }
        }

        private void StopForm_Load(object? sender, EventArgs e)
        {
            mainTimer.Start();
            blinkTimer.Start();

            RegisterConfiguredHotkeys();
        }

        private void RegisterConfiguredHotkeys()
        {
            ParseAndRegister(HOTKEY_ID_STOP, JsonConfigService.Settings.HotkeyStop);
            ParseAndRegister(HOTKEY_ID_PAUSE, JsonConfigService.Settings.HotkeyPause);
            RegisterHotKey(this.Handle, HOTKEY_ID_MUTE, MOD_ALT, (int)Keys.M);
        }

        private void ParseAndRegister(int id, string combo)
        {
            try
            {
                int mod = 0;
                int vk = 0;

                string[] parts = combo.Split('+');
                foreach (var p in parts)
                {
                    string t = p.Trim().ToLowerInvariant();
                    if (t == "alt") mod |= MOD_ALT;
                    else if (t == "ctrl" || t == "control") mod |= MOD_CONTROL;
                    else if (t == "shift") mod |= MOD_SHIFT;
                    else
                    {
                        if (Enum.TryParse<Keys>(p.Trim(), true, out var k))
                        {
                            vk = (int)k;
                        }
                    }
                }

                if (vk != 0)
                {
                    RegisterHotKey(this.Handle, id, mod, vk);
                }
            }
            catch { }
        }

        private void StopForm_FormClosing(object? sender, FormClosingEventArgs e)
        {
            mainTimer.Stop();
            blinkTimer.Stop();
            UnregisterHotKey(this.Handle, HOTKEY_ID_STOP);
            UnregisterHotKey(this.Handle, HOTKEY_ID_PAUSE);
            UnregisterHotKey(this.Handle, HOTKEY_ID_MUTE);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var pen = new Pen(Master.biblioteca.borderColor, 1.5f);
            e.Graphics.DrawRectangle(pen, 0, 0, this.Width - 1, this.Height - 1);
        }

        private void StopForm_MouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0);
            }
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                if (id == HOTKEY_ID_STOP)
                {
                    RequestStop();
                }
                else if (id == HOTKEY_ID_PAUSE)
                {
                    TogglePause();
                }
                else if (id == HOTKEY_ID_MUTE)
                {
                    ToggleMute();
                }
            }
        }

        private void RequestStop()
        {
            mainTimer.Stop();
            blinkTimer.Stop();
            OnStopRequested?.Invoke();
            this.Close();
        }
    }
}
