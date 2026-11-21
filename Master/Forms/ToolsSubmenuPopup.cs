using System;
using System.Drawing;
using System.Windows.Forms;
using FontAwesome.Sharp;
using Master.Services;

namespace Master.Forms
{
    public class ToolsSubmenuPopup : Form
    {
        private IconButton _btnColorPicker;
        private IconButton _btnScreenRecorder;
        private System.Windows.Forms.Timer _closeTimer;
        private Control? _anchorControl;
        private Color _currentBorderColor = Color.FromArgb(0, 255, 0);

        public ToolsSubmenuPopup()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.ShowInTaskbar = false;
            this.StartPosition = FormStartPosition.Manual;
            this.Size = new Size(180, 74);
            this.DoubleBuffered = true;

            _btnScreenRecorder = new IconButton
            {
                Dock = DockStyle.Bottom,
                Height = 36,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                IconChar = IconChar.Video,
                IconSize = 16,
                TextImageRelation = TextImageRelation.ImageBeforeText,
                TextAlign = ContentAlignment.MiddleLeft,
                ImageAlign = ContentAlignment.MiddleLeft,
                Cursor = Cursors.Hand,
                Padding = new Padding(8, 0, 0, 0),
                Text = "  Gravador de Tela"
            };
            _btnScreenRecorder.FlatAppearance.BorderSize = 0;
            _btnScreenRecorder.Click += (s, e) =>
            {
                HidePopup();
                Master.biblioteca._formSystem?.MenuSelect(SistemaMenu.ScreenRecorder, LanguageManager.Get("rato.screenrecorder.title"));
            };
            _btnScreenRecorder.MouseEnter += (s, e) => ResetCloseTimer();
            _btnScreenRecorder.MouseLeave += (s, e) => StartCloseTimer();

            _btnColorPicker = new IconButton
            {
                Dock = DockStyle.Top,
                Height = 36,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                IconChar = IconChar.EyeDropper,
                IconSize = 16,
                TextImageRelation = TextImageRelation.ImageBeforeText,
                TextAlign = ContentAlignment.MiddleLeft,
                ImageAlign = ContentAlignment.MiddleLeft,
                Cursor = Cursors.Hand,
                Padding = new Padding(8, 0, 0, 0),
                Text = "  Color Picker"
            };
            _btnColorPicker.FlatAppearance.BorderSize = 0;
            _btnColorPicker.Click += (s, e) =>
            {
                HidePopup();
                Master.biblioteca._formSystem?.MenuSelect(SistemaMenu.ColorPicker, "Color Picker");
            };
            _btnColorPicker.MouseEnter += (s, e) => ResetCloseTimer();
            _btnColorPicker.MouseLeave += (s, e) => StartCloseTimer();

            this.Controls.Add(_btnColorPicker);
            this.Controls.Add(_btnScreenRecorder);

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
            this.Paint += ToolsSubmenuPopup_Paint;
        }

        private void ToolsSubmenuPopup_Paint(object? sender, PaintEventArgs e)
        {
            using var pen = new Pen(_currentBorderColor, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, this.Width - 1, this.Height - 1);
        }

        public void SetAnchorControl(Control anchor)
        {
            _anchorControl = anchor;
        }

        public void ShowAt(Point screenPoint, bool isDark, Color borderColor)
        {
            _currentBorderColor = borderColor;
            ApplyTheme(isDark);
            ApplyLanguage();

            this.Location = screenPoint;
            if (!this.Visible)
            {
                this.Show();
            }
            this.BringToFront();
            ResetCloseTimer();
        }

        public void HidePopup()
        {
            _closeTimer.Stop();
            this.Hide();
        }

        public void StartCloseTimer()
        {
            _closeTimer.Stop();
            _closeTimer.Start();
        }

        public void ResetCloseTimer()
        {
            _closeTimer.Stop();
        }

        public void ApplyTheme(bool isDark)
        {
            Color bg = isDark ? Color.FromArgb(40, 40, 40) : Color.FromArgb(224, 224, 224);
            Color fg = isDark ? Color.White : Color.Black;
            Color btnHover = isDark ? Color.FromArgb(55, 55, 60) : Color.FromArgb(205, 205, 210);

            this.BackColor = bg;

            _btnColorPicker.BackColor = bg;
            _btnColorPicker.ForeColor = fg;
            _btnColorPicker.IconColor = fg;
            _btnColorPicker.FlatAppearance.MouseOverBackColor = btnHover;

            _btnScreenRecorder.BackColor = bg;
            _btnScreenRecorder.ForeColor = fg;
            _btnScreenRecorder.IconColor = fg;
            _btnScreenRecorder.FlatAppearance.MouseOverBackColor = btnHover;

            this.Invalidate();
        }

        public void ApplyLanguage()
        {
            _btnColorPicker.Text = "  " + LanguageManager.Get("rato.menu.colorpicker").ToUpperInvariant();
            _btnScreenRecorder.Text = "  " + LanguageManager.Get("rato.menu.screenrecorder").ToUpperInvariant();
        }
    }
}
