using System;
using System.Drawing;
using System.Windows.Forms;
using FontAwesome.Sharp;
using Master.Services;

namespace Master.Forms
{
    public class SystemSubmenuPopup : Form
    {
        private IconButton _btnSystemInfo;
        private System.Windows.Forms.Timer _closeTimer;
        private Control? _anchorControl;
        private Color _currentBorderColor = Color.FromArgb(0, 255, 0);

        public SystemSubmenuPopup()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.ShowInTaskbar = false;
            this.StartPosition = FormStartPosition.Manual;
            this.Size = new Size(180, 74);
            this.DoubleBuffered = true;

            _btnSystemInfo = new IconButton
            {
                Dock = DockStyle.Top,
                Height = 36,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                IconChar = IconChar.CircleInfo,
                IconSize = 16,
                TextImageRelation = TextImageRelation.ImageBeforeText,
                TextAlign = ContentAlignment.MiddleLeft,
                ImageAlign = ContentAlignment.MiddleLeft,
                Cursor = Cursors.Hand,
                Padding = new Padding(8, 0, 0, 0),
                Text = "  INFORMAÇÕES"
            };
            _btnSystemInfo.FlatAppearance.BorderSize = 0;
            _btnSystemInfo.Click += (s, e) =>
            {
                HidePopup();
                Master.biblioteca._formSystem?.MenuSelect(SistemaMenu.SystemInfo, "INFORMAÇÕES DO SISTEMA");
            };
            _btnSystemInfo.MouseEnter += (s, e) => ResetCloseTimer();
            _btnSystemInfo.MouseLeave += (s, e) => StartCloseTimer();

            this.Controls.Add(_btnSystemInfo);
            var gameMonitor = new IconButton
            {
                Dock = DockStyle.Bottom, Height = 36, FlatStyle = FlatStyle.Flat,
                IconChar = IconChar.ChartLine, IconSize = 16, Text = "  MONITOR DE JOGO",
                TextImageRelation = TextImageRelation.ImageBeforeText, TextAlign = ContentAlignment.MiddleLeft,
                ImageAlign = ContentAlignment.MiddleLeft, Cursor = Cursors.Hand, Padding = new Padding(8, 0, 0, 0)
            };
            gameMonitor.FlatAppearance.BorderSize = 0;
            gameMonitor.Click += (_, _) =>
            {
                HidePopup();
                Master.biblioteca._formSystem?.MenuSelect(SistemaMenu.GameMonitor, Master.Controls.GameMonitorControl.PageTitle);
            };
            gameMonitor.MouseEnter += (_, _) => ResetCloseTimer();
            gameMonitor.MouseLeave += (_, _) => StartCloseTimer();
            Controls.Add(gameMonitor);

            _closeTimer = new System.Windows.Forms.Timer
            {
                Interval = 350
            };
            _closeTimer.Tick += (s, e) =>
            {
                Point cur = Cursor.Position;
                bool inPopup = this.Bounds.Contains(cur);
                bool inAnchor = _anchorControl != null && _anchorControl.RectangleToScreen(_anchorControl.ClientRectangle).Contains(cur);

                if (!inPopup && !inAnchor)
                {
                    HidePopup();
                }
            };

            this.MouseEnter += (s, e) => ResetCloseTimer();
            this.MouseLeave += (s, e) => StartCloseTimer();
            this.Paint += (s, e) =>
            {
                using var p = new Pen(_currentBorderColor, 1);
                e.Graphics.DrawRectangle(p, 0, 0, this.Width - 1, this.Height - 1);
            };
        }

        public void SetAnchorControl(Control anchor)
        {
            _anchorControl = anchor;
        }

        public void ShowAt(Point screenPoint, bool isDark, Color borderColor)
        {
            _currentBorderColor = borderColor;
            ApplyTheme(isDark);
            this.Location = screenPoint;

            if (!this.Visible)
            {
                this.Show();
            }
            this.BringToFront();
            this.Invalidate();
            StartCloseTimer();
        }

        public void HidePopup()
        {
            _closeTimer.Stop();
            this.Hide();
        }

        public void ResetCloseTimer()
        {
            _closeTimer.Stop();
        }

        public void StartCloseTimer()
        {
            _closeTimer.Stop();
            _closeTimer.Start();
        }

        public void ApplyTheme(bool isDark) => Master.Controls.PanelTheme.Apply(this);

        public void ApplyLanguage()
        {
            _btnSystemInfo.Text = "  INFORMAÇÕES";
        }
    }
}
