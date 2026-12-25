using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Master.Services;

namespace Master.Forms
{
    public class DesktopHudAlignmentToolbar : Form
    {
        private static DesktopHudAlignmentToolbar? _instance;
        public static DesktopHudAlignmentToolbar Instance => _instance ??= new DesktopHudAlignmentToolbar();

        private readonly ToolTip _tip = new();
        private Label _lblTitle = null!;
        private bool _isDragging = false;
        private Point _dragStartCursor;
        private Point _dragStartLocation;

        public DesktopHudAlignmentToolbar()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.ShowInTaskbar = false;
            this.TopMost = true;
            this.StartPosition = FormStartPosition.Manual;
            this.Size = new Size(320, 135);
            this.BackColor = Color.FromArgb(24, 24, 28);
            this.DoubleBuffered = true;

            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);

            InitializeControls();
        }

        private void InitializeControls()
        {
            // Cabeçalho / Barra de título arrastável
            var pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 26,
                BackColor = Color.FromArgb(18, 18, 22),
                Cursor = Cursors.SizeAll
            };

            _lblTitle = new Label
            {
                Text = "⛶ Alinhamento de Widgets (0)",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = Master.biblioteca.borderColor,
                Location = new Point(8, 4),
                AutoSize = true,
                Cursor = Cursors.SizeAll
            };
            pnlHeader.Controls.Add(_lblTitle);

            var btnClose = new Label
            {
                Text = "✕",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(180, 180, 180),
                Location = new Point(this.Width - 24, 4),
                Size = new Size(18, 18),
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand
            };
            btnClose.MouseEnter += (s, e) => btnClose.ForeColor = Color.Red;
            btnClose.MouseLeave += (s, e) => btnClose.ForeColor = Master.Controls.PanelTheme.Text;
            btnClose.Click += (s, e) => DesktopHudManager.ClearSelection();
            pnlHeader.Controls.Add(btnClose);

            // Arrastar barra
            pnlHeader.MouseDown += OnHeaderMouseDown;
            pnlHeader.MouseMove += OnHeaderMouseMove;
            pnlHeader.MouseUp += OnHeaderMouseUp;
            _lblTitle.MouseDown += OnHeaderMouseDown;
            _lblTitle.MouseMove += OnHeaderMouseMove;
            _lblTitle.MouseUp += OnHeaderMouseUp;

            this.Controls.Add(pnlHeader);

            // Linha 1 de Botões: Alinhamento Posicional
            int btnY1 = 32;
            int btnSize = 28;
            int gap = 4;
            int curX = 8;

            AddToolButton("⬅", "Alinhar à Esquerda (Left)", curX, btnY1, btnSize, () => DesktopHudManager.AlignSelectedLeft());
            curX += btnSize + gap;
            AddToolButton("↔", "Centralizar Horizontalmente", curX, btnY1, btnSize, () => DesktopHudManager.AlignSelectedCenterH());
            curX += btnSize + gap;
            AddToolButton("➡", "Alinhar à Direita (Right)", curX, btnY1, btnSize, () => DesktopHudManager.AlignSelectedRight());
            curX += btnSize + gap + 6;

            AddToolButton("⬆", "Alinhar ao Topo (Top)", curX, btnY1, btnSize, () => DesktopHudManager.AlignSelectedTop());
            curX += btnSize + gap;
            AddToolButton("↕", "Centralizar Verticalmente", curX, btnY1, btnSize, () => DesktopHudManager.AlignSelectedCenterV());
            curX += btnSize + gap;
            AddToolButton("⬇", "Alinhar à Base (Bottom)", curX, btnY1, btnSize, () => DesktopHudManager.AlignSelectedBottom());
            curX += btnSize + gap + 6;

            AddToolButton("✕", "Desmarcar Seleção de Widgets", curX, btnY1, btnSize, () => DesktopHudManager.ClearSelection(), Color.FromArgb(60, 30, 30));

            // Linha 2 de Botões: Tamanho e Espaçamento
            int btnY2 = 66;
            curX = 8;
            int btnW2 = 42;

            AddWideToolButton("📏 Larg", "Igualar Larguras de todos os widgets selecionados", curX, btnY2, btnW2, btnSize, () => DesktopHudManager.MakeSameWidth());
            curX += btnW2 + gap;
            AddWideToolButton("📐 Alt", "Igualar Alturas de todos os widgets selecionados", curX, btnY2, btnW2, btnSize, () => DesktopHudManager.MakeSameHeight());
            curX += btnW2 + gap + 4;

            AddWideToolButton("📶 Esp.V", "Distribuir Verticalmente com espaçamento uniforme", curX, btnY2, btnW2, btnSize, () => DesktopHudManager.DistributeVertical());
            curX += btnW2 + gap;
            AddWideToolButton("📊 Esp.H", "Distribuir Horizontalmente com espaçamento uniforme", curX, btnY2, btnW2, btnSize, () => DesktopHudManager.DistributeHorizontal());
            curX += btnW2 + gap + 4;

            AddWideToolButton("📑 4px", "Organizar Coluna Perfeita: Mesma largura e espaçamento vertical de 4px", curX, btnY2, btnW2, btnSize, () => DesktopHudManager.SnapColumnStack(4), Color.FromArgb(0, 110, 60));
            curX += btnW2 + gap;
            AddWideToolButton("📑 0px", "Organizar Coluna Grudada: Mesma largura e espaçamento vertical de 0px", curX, btnY2, btnW2, btnSize, () => DesktopHudManager.SnapColumnStack(0), Color.FromArgb(0, 80, 110));

            AddWideToolButton("↑ Camada", "Mover seleção uma camada para frente", 8, 99, 80, 27,
                () => DesktopHudManager.MoveWidgetLayers(DesktopHudManager.GetSelectedForms().Select(form => form.Config.Id), -1));
            AddWideToolButton("↓ Camada", "Mover seleção uma camada para trás", 96, 99, 80, 27,
                () => DesktopHudManager.MoveWidgetLayers(DesktopHudManager.GetSelectedForms().Select(form => form.Config.Id), 1));
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var parameters = base.CreateParams;
                parameters.ExStyle = (parameters.ExStyle & ~0x00040000) | 0x00000080;
                return parameters;
            }
        }

        private void AddToolButton(string icon, string tip, int x, int y, int size, Action onClick, Color? customBg = null)
        {
            var btn = new Button
            {
                Text = icon,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Location = new Point(x, y),
                Size = new Size(size, size),
                FlatStyle = FlatStyle.Flat,
                BackColor = customBg ?? Color.FromArgb(42, 42, 48),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = Color.FromArgb(70, 70, 78);
            _tip.SetToolTip(btn, tip);
            btn.Click += (s, e) => onClick();
            this.Controls.Add(btn);
        }

        private void AddWideToolButton(string text, string tip, int x, int y, int w, int h, Action onClick, Color? customBg = null)
        {
            var btn = new Button
            {
                Text = text,
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                Location = new Point(x, y),
                Size = new Size(w, h),
                FlatStyle = FlatStyle.Flat,
                BackColor = customBg ?? Color.FromArgb(42, 42, 48),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = Color.FromArgb(70, 70, 78);
            _tip.SetToolTip(btn, tip);
            btn.Click += (s, e) => onClick();
            this.Controls.Add(btn);
        }

        public void UpdateCount(int count, Point? anchorPoint = null)
        {
            Master.Controls.PanelTheme.Apply(this);
            _lblTitle.Text = $"⛶ Alinhamento de Widgets ({count})";
            if (anchorPoint.HasValue && !this.Visible)
            {
                int posX = Math.Max(10, anchorPoint.Value.X);
                int posY = Math.Max(10, anchorPoint.Value.Y - this.Height - 10);
                var screen = Screen.FromPoint(anchorPoint.Value);
                if (posY < screen.WorkingArea.Top) posY = anchorPoint.Value.Y + 20;
                if (posX + this.Width > screen.WorkingArea.Right) posX = screen.WorkingArea.Right - this.Width - 10;
                this.Location = new Point(posX, posY);
            }
        }

        private void OnHeaderMouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _isDragging = true;
                _dragStartCursor = Cursor.Position;
                _dragStartLocation = this.Location;
            }
        }

        private void OnHeaderMouseMove(object? sender, MouseEventArgs e)
        {
            if (_isDragging)
            {
                int dx = Cursor.Position.X - _dragStartCursor.X;
                int dy = Cursor.Position.Y - _dragStartCursor.Y;
                this.Location = new Point(_dragStartLocation.X + dx, _dragStartLocation.Y + dy);
            }
        }

        private void OnHeaderMouseUp(object? sender, MouseEventArgs e)
        {
            _isDragging = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var borderPen = new Pen(Master.biblioteca.borderColor, 1.5f);
            e.Graphics.DrawRectangle(borderPen, 0, 0, this.Width - 1, this.Height - 1);
        }
    }
}
