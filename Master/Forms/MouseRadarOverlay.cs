using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Master.Forms
{
    public class MouseRadarOverlay : Form
    {
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_LAYERED = 0x00080000;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        private System.Windows.Forms.Timer _animTimer;
        private int _frame = 0;
        private const int TOTAL_FRAMES = 26;
        private Point _center;
        private Color _radarColor = Color.FromArgb(0, 255, 120);

        public MouseRadarOverlay(Point cursorPosition, Color? color = null)
        {
            _center = cursorPosition;
            if (color.HasValue) _radarColor = color.Value;

            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.Manual;
            this.ShowInTaskbar = false;
            this.TopMost = true;
            this.DoubleBuffered = true;

            int size = 180;
            this.Size = new Size(size, size);
            this.Location = new Point(_center.X - size / 2, _center.Y - size / 2);

            this.BackColor = Color.Magenta;
            this.TransparencyKey = Color.Magenta;

            _animTimer = new System.Windows.Forms.Timer { Interval = 16 };
            _animTimer.Tick += AnimTimer_Tick;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            _animTimer.Start();
        }

        private void AnimTimer_Tick(object? sender, EventArgs e)
        {
            _frame++;
            if (_frame >= TOTAL_FRAMES)
            {
                _animTimer.Stop();
                this.Close();
                this.Dispose();
                return;
            }

            this.Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int cx = this.Width / 2;
            int cy = this.Height / 2;

            double progress = (double)_frame / TOTAL_FRAMES;
            int alpha1 = Math.Max(0, Math.Min(255, (int)(255 * (1.0 - progress))));

            // Ring 1 (expands from 10px to 80px radius)
            float r1 = (float)(10 + progress * 70);
            using (var pen1 = new Pen(Color.FromArgb(alpha1, _radarColor), 2.5f))
            {
                g.DrawEllipse(pen1, cx - r1, cy - r1, r1 * 2, r1 * 2);
            }

            // Ring 2 (delayed expansion)
            if (_frame > 5)
            {
                double prog2 = (double)(_frame - 5) / (TOTAL_FRAMES - 5);
                int alpha2 = Math.Max(0, Math.Min(255, (int)(220 * (1.0 - prog2))));
                float r2 = (float)(8 + prog2 * 60);
                using (var pen2 = new Pen(Color.FromArgb(alpha2, _radarColor), 2.0f))
                {
                    g.DrawEllipse(pen2, cx - r2, cy - r2, r2 * 2, r2 * 2);
                }
            }

            // Center target dot
            int alphaDot = Math.Max(0, Math.Min(255, (int)(255 * (1.0 - progress * 0.7))));
            using (var brushDot = new SolidBrush(Color.FromArgb(alphaDot, _radarColor)))
            {
                g.FillEllipse(brushDot, cx - 4, cy - 4, 8, 8);
            }
        }

        public static void Trigger(Point position, Color? accentColor = null)
        {
            try
            {
                var overlay = new MouseRadarOverlay(position, accentColor ?? Master.biblioteca.borderColor);
                overlay.Show();
            }
            catch { }
        }
    }
}
