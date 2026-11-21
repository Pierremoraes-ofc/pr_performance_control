using System;
using System.Drawing;
using System.Windows.Forms;
using FontAwesome.Sharp;
using Master.Services;

namespace Master.Forms
{
    public class DesktopSubmenuPopup : Form
    {
        private readonly IconButton[] _buttons;
        private readonly System.Windows.Forms.Timer _closeTimer;
        private Control? _anchorControl;
        private Color _currentBorderColor = Color.FromArgb(0, 255, 0);

        private static readonly (string Text, IconChar Icon, SistemaMenu Menu)[] Items = new[]
        {
            ("CPU", IconChar.Microchip, SistemaMenu.DesktopCpu),
            ("GPU", IconChar.Tv, SistemaMenu.DesktopGpu),
            ("RAM", IconChar.Memory, SistemaMenu.DesktopRam),
            ("REDE", IconChar.NetworkWired, SistemaMenu.DesktopNetwork),
            ("DISCOS", IconChar.Hdd, SistemaMenu.DesktopDisks),
            ("USB", IconChar.Usb, SistemaMenu.DesktopUsb),
            ("MOTHERBOARD", IconChar.Server, SistemaMenu.DesktopMotherboard),
            ("EXTRAS", IconChar.PlusCircle, SistemaMenu.DesktopExtras)
        };

        public DesktopSubmenuPopup()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.ShowInTaskbar = false;
            this.StartPosition = FormStartPosition.Manual;
            this.Size = new Size(180, Items.Length * 30 + 4);
            this.DoubleBuffered = true;

            _buttons = new IconButton[Items.Length];

            var pnlContainer = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                Padding = new Padding(2)
            };

            for (int i = 0; i < Items.Length; i++)
            {
                int index = i;
                var item = Items[i];
                var btn = new IconButton
                {
                    Dock = DockStyle.Top,
                    Height = 30,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                    IconChar = item.Icon,
                    IconSize = 16,
                    TextImageRelation = TextImageRelation.ImageBeforeText,
                    TextAlign = ContentAlignment.MiddleLeft,
                    ImageAlign = ContentAlignment.MiddleLeft,
                    Cursor = Cursors.Hand,
                    Padding = new Padding(8, 0, 0, 0),
                    Text = "  " + item.Text
                };
                btn.FlatAppearance.BorderSize = 0;
                btn.Click += (s, e) =>
                {
                    HidePopup();
                    Master.biblioteca._formSystem?.MenuSelect(item.Menu, "ÁREA DE TRABALHO - " + item.Text.ToUpperInvariant());
                };
                btn.MouseEnter += (s, e) => ResetCloseTimer();
                btn.MouseLeave += (s, e) => StartCloseTimer();

                _buttons[i] = btn;
            }

            // Adiciona em ordem invertida para que o Dock=Top respeite a ordem normal
            for (int i = Items.Length - 1; i >= 0; i--)
            {
                pnlContainer.Controls.Add(_buttons[i]);
            }

            this.Controls.Add(pnlContainer);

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

        public void ApplyTheme(bool isDark)
        {
            Color bg = isDark ? Color.FromArgb(32, 34, 40) : Color.FromArgb(240, 240, 240);
            Color fg = isDark ? Color.White : Color.FromArgb(20, 20, 20);
            Color btnHover = isDark ? Color.FromArgb(55, 55, 60) : Color.FromArgb(205, 205, 210);

            this.BackColor = bg;
            foreach (var btn in _buttons)
            {
                btn.BackColor = bg;
                btn.ForeColor = fg;
                btn.IconColor = fg;
                btn.FlatAppearance.MouseOverBackColor = btnHover;
            }

            this.Invalidate();
        }

        public void ApplyLanguage()
        {
            for (int i = 0; i < Items.Length; i++)
            {
                _buttons[i].Text = "  " + Items[i].Text;
            }
        }
    }
}
