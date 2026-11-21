using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Timers;
using System.Windows.Forms;

namespace Master.Forms
{
    public partial class AreaForm : Form
    {
        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HT_CAPTION = 0x2;

        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        private Point startPos;
        private Size curSize;

        private System.Timers.Timer resizeTimer = new System.Timers.Timer();

        private int maxWidth = 4096;
        private int maxHeight = 4096;

        public Action<int, int>? OnAreaResized;
        public Action<int, int>? OnAreaMoved;

        private Button dragBtn;
        private Button titleBtn;

        public AreaForm()
        {
            dragBtn = new Button();
            titleBtn = new Button();

            this.SuspendLayout();

            // dragBtn
            dragBtn.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            dragBtn.BackColor = Color.FromArgb(255, 128, 128);
            dragBtn.Enabled = false;
            dragBtn.FlatAppearance.BorderColor = Color.Red;
            dragBtn.FlatStyle = FlatStyle.Flat;
            dragBtn.Location = new Point(384, 244);
            dragBtn.Name = "dragBtn";
            dragBtn.Size = new Size(84, 64);
            dragBtn.Text = "Drag here to resize";
            dragBtn.UseVisualStyleBackColor = false;

            // titleBtn
            titleBtn.BackColor = Color.FromArgb(255, 128, 128);
            titleBtn.Enabled = false;
            titleBtn.FlatAppearance.BorderColor = Color.Red;
            titleBtn.FlatStyle = FlatStyle.Flat;
            titleBtn.Location = new Point(12, 12);
            titleBtn.Name = "titleBtn";
            titleBtn.Size = new Size(82, 27);
            titleBtn.Text = "Screen area";
            titleBtn.UseVisualStyleBackColor = false;

            // AreaForm
            this.AutoScaleDimensions = new SizeF(7F, 15F);
            this.AutoScaleMode = AutoScaleMode.Font;
            this.BackColor = Color.MediumBlue;
            this.ClientSize = new Size(480, 320);
            this.Controls.Add(titleBtn);
            this.Controls.Add(dragBtn);
            this.FormBorderStyle = FormBorderStyle.None;
            this.MinimumSize = new Size(160, 160);
            this.Name = "AreaForm";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Text = "AreaForm";
            this.TransparencyKey = Color.MediumBlue;
            this.TopMost = true;

            this.ResizeEnd += AreaForm_ResizeEnd;
            this.LocationChanged += AreaForm_LocationChanged;
            this.SizeChanged += AreaForm_SizeChanged;
            this.MouseDown += AreaForm_MouseDown;
            this.MouseUp += AreaForm_MouseUp;

            this.ResumeLayout(false);

            resizeTimer.Elapsed += new ElapsedEventHandler(resizeTimer_Elapsed);
            resizeTimer.Interval = 50;
        }

        private void resizeTimer_Elapsed(object? sender, ElapsedEventArgs e)
        {
            try
            {
                if (this.IsDisposed || !this.IsHandleCreated) return;
                this.Invoke((MethodInvoker)(() =>
                {
                    Point curPos = this.PointToClient(Cursor.Position);

                    int newWidth = curSize.Width + curPos.X - startPos.X;
                    int newHeight = curSize.Height + curPos.Y - startPos.Y;

                    if (newWidth > maxWidth) newWidth = maxWidth;
                    if (newHeight > maxHeight) newHeight = maxHeight;
                    if (newWidth < 160) newWidth = 160;
                    if (newHeight < 160) newHeight = 160;

                    this.Size = new Size(newWidth, newHeight);
                    OnAreaResized?.Invoke(newWidth, newHeight);
                }));
            }
            catch { }
        }

        public void SetMaximumArea(int maxW, int maxH)
        {
            maxWidth = maxW;
            maxHeight = maxH;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ControlPaint.DrawBorder(e.Graphics, ClientRectangle, Color.Red, ButtonBorderStyle.Solid);
        }

        private void AreaForm_ResizeEnd(object? sender, EventArgs e)
        {
            if (this.Left < 0) this.Left = 0;
            if (this.Top < 0) this.Top = 0;

            if (this.Left + this.Width > maxWidth) this.Left = maxWidth - this.Width;
            if (this.Top + this.Height > maxHeight) this.Top = maxHeight - this.Height;
        }

        private void AreaForm_LocationChanged(object? sender, EventArgs e)
        {
            OnAreaMoved?.Invoke(this.Left, this.Top);
        }

        private void AreaForm_SizeChanged(object? sender, EventArgs e)
        {
            OnAreaResized?.Invoke(this.Width, this.Height);
        }

        private void AreaForm_MouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Point downPos = this.PointToClient(Cursor.Position);
                if ((downPos.X > dragBtn.Location.X && downPos.X < dragBtn.Location.X + dragBtn.Width &&
                    downPos.Y > dragBtn.Location.Y && downPos.Y < dragBtn.Location.Y + dragBtn.Height) ||
                    (downPos.X > this.Width - 60 && downPos.Y > this.Height - 60))
                {
                    Cursor.Current = Cursors.SizeNWSE;
                    startPos = downPos;
                    curSize = this.Size;
                    resizeTimer.Start();
                }
                else
                {
                    Cursor.Current = Cursors.SizeAll;
                    ReleaseCapture();
                    SendMessage(Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0);
                }
            }
        }

        private void AreaForm_MouseUp(object? sender, MouseEventArgs e)
        {
            resizeTimer.Stop();
            Cursor.Current = Cursors.Default;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                resizeTimer?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
