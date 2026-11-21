using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using FontAwesome.Sharp;
using Master.Services;

namespace Master.Forms
{
    public class ScreenRecorderPreviewForm : Form
    {
        private Panel _panelTop;
        private IconPictureBox _iconHeader;
        private Label _lblTitle;
        private Label _lblInfo;
        private IconButton _btnClose;
        private PictureBox _picPreview;

        private bool _dragging;
        private Point _dragCursor;
        private Point _dragForm;

        public Action? OnCloseRequested;

        public ScreenRecorderPreviewForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();

            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.Manual;
            this.ShowInTaskbar = false;
            this.Size = new Size(420, 430);
            this.DoubleBuffered = true;

            // Top Header Panel
            _panelTop = new Panel
            {
                Dock = DockStyle.Top,
                Height = 36,
                BackColor = Color.FromArgb(40, 40, 40)
            };
            _panelTop.MouseDown += PanelTop_MouseDown;
            _panelTop.MouseMove += PanelTop_MouseMove;
            _panelTop.MouseUp += PanelTop_MouseUp;

            _iconHeader = new IconPictureBox
            {
                Location = new Point(8, 8),
                Size = new Size(20, 20),
                IconChar = IconChar.Tv,
                IconSize = 18,
                IconColor = Color.FromArgb(0, 200, 255),
                BackColor = Color.Transparent,
                SizeMode = PictureBoxSizeMode.CenterImage
            };
            _iconHeader.MouseDown += PanelTop_MouseDown;
            _iconHeader.MouseMove += PanelTop_MouseMove;
            _iconHeader.MouseUp += PanelTop_MouseUp;

            _lblTitle = new Label
            {
                Location = new Point(32, 8),
                Size = new Size(220, 20),
                Font = new Font("Source Code Pro", 9.5F, FontStyle.Bold),
                ForeColor = Color.White,
                Text = "PRÉ-VISUALIZAÇÃO",
                TextAlign = ContentAlignment.MiddleLeft
            };
            _lblTitle.MouseDown += PanelTop_MouseDown;
            _lblTitle.MouseMove += PanelTop_MouseMove;
            _lblTitle.MouseUp += PanelTop_MouseUp;

            _lblInfo = new Label
            {
                Location = new Point(230, 8),
                Size = new Size(150, 20),
                Font = new Font("Segoe UI", 8F),
                ForeColor = Color.Gray,
                Text = "1920x1080",
                TextAlign = ContentAlignment.MiddleRight
            };

            _btnClose = new IconButton
            {
                Location = new Point(386, 7),
                Size = new Size(24, 22),
                FlatStyle = FlatStyle.Flat,
                IconChar = IconChar.Xmark,
                IconSize = 14,
                IconColor = Color.White,
                Cursor = Cursors.Hand
            };
            _btnClose.FlatAppearance.BorderSize = 0;
            _btnClose.Click += (s, e) =>
            {
                OnCloseRequested?.Invoke();
                this.Hide();
            };

            _panelTop.Controls.Add(_iconHeader);
            _panelTop.Controls.Add(_lblTitle);
            _panelTop.Controls.Add(_lblInfo);
            _panelTop.Controls.Add(_btnClose);

            // Live Preview PictureBox
            _picPreview = new PictureBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(18, 20, 24),
                SizeMode = PictureBoxSizeMode.Zoom
            };

            this.Controls.Add(_picPreview);
            this.Controls.Add(_panelTop);

            this.Load += (s, e) => Cfg_Style();
            this.Paint += ScreenRecorderPreviewForm_Paint;

            this.ResumeLayout(false);
        }

        private void ScreenRecorderPreviewForm_Paint(object? sender, PaintEventArgs e)
        {
            var corners = Master.biblioteca.GetSelectedCorners(
                Master.biblioteca.MasterTopLeft,
                Master.biblioteca.MasterTopRight,
                Master.biblioteca.MasterBottomRight,
                Master.biblioteca.MasterBottomLeft
            );

            Master.biblioteca.FormRegionAndBorder(
                this,
                Master.biblioteca.MasterBorderRadius,
                e.Graphics,
                Master.biblioteca.borderColor,
                Master.biblioteca.MasterBorderSize,
                corners
            );
        }

        public void Cfg_Style()
        {
            bool isDark = Master.biblioteca.DayNight == 1;
            Color bg = isDark ? Color.FromArgb(40, 40, 40) : Color.FromArgb(224, 224, 224);
            Color fg = isDark ? Color.White : Color.Black;

            _panelTop.BackColor = bg;
            _lblTitle.ForeColor = fg;
            _btnClose.IconColor = fg;
            _picPreview.BackColor = isDark ? Color.FromArgb(18, 20, 24) : Color.FromArgb(235, 238, 242);
            this.Opacity = Master.biblioteca.SystemOpacity;
            this.Invalidate();
        }

        public void SetPreviewImage(Bitmap? bmp, string infoText)
        {
            try
            {
                if (this.IsDisposed || !this.IsHandleCreated) return;

                var old = _picPreview.Image;
                _picPreview.Image = bmp;
                old?.Dispose();

                if (!string.IsNullOrEmpty(infoText))
                {
                    _lblInfo.Text = infoText;
                }
            }
            catch { }
        }

        #region Drag Sync With DockManager

        private void PanelTop_MouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Master.biblioteca.DockManager.Master != null)
            {
                _dragging = true;
                _dragCursor = Cursor.Position;
                _dragForm = Master.biblioteca.DockManager.Master.Location;
            }
        }

        private void PanelTop_MouseMove(object? sender, MouseEventArgs e)
        {
            if (!_dragging || Master.biblioteca.DockManager.Master == null)
                return;

            Point diff = Point.Subtract(Cursor.Position, new Size(_dragCursor));
            Master.biblioteca.DockManager.Master.Location = Point.Add(_dragForm, new Size(diff));
        }

        private void PanelTop_MouseUp(object? sender, MouseEventArgs e)
        {
            _dragging = false;
        }

        #endregion
    }
}
