using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Master.Services
{
    public class DarkMenuColorTable : ProfessionalColorTable
    {
        private readonly bool _isDark;

        public DarkMenuColorTable(bool isDark)
        {
            _isDark = isDark;
        }

        public override Color ToolStripDropDownBackground => _isDark ? Color.FromArgb(28, 30, 36) : Color.FromArgb(245, 245, 248);
        public override Color MenuBorder => _isDark ? Color.FromArgb(50, 55, 65) : Color.FromArgb(200, 205, 215);
        public override Color MenuItemBorder => Color.Transparent;

        // Hover / Seleção
        public override Color MenuItemSelected => _isDark ? Color.FromArgb(0, 122, 204) : Color.FromArgb(204, 232, 255);
        public override Color MenuItemSelectedGradientBegin => _isDark ? Color.FromArgb(0, 122, 204) : Color.FromArgb(204, 232, 255);
        public override Color MenuItemSelectedGradientEnd => _isDark ? Color.FromArgb(0, 122, 204) : Color.FromArgb(204, 232, 255);

        // Barra e Menus
        public override Color MenuStripGradientBegin => _isDark ? Color.FromArgb(28, 30, 36) : Color.FromArgb(245, 245, 248);
        public override Color MenuStripGradientEnd => _isDark ? Color.FromArgb(28, 30, 36) : Color.FromArgb(245, 245, 248);

        // Coluna de Imagem / Check (Gutter) - mesma cor do fundo para efeito contínuo e moderno
        public override Color ImageMarginGradientBegin => _isDark ? Color.FromArgb(28, 30, 36) : Color.FromArgb(245, 245, 248);
        public override Color ImageMarginGradientMiddle => _isDark ? Color.FromArgb(28, 30, 36) : Color.FromArgb(245, 245, 248);
        public override Color ImageMarginGradientEnd => _isDark ? Color.FromArgb(28, 30, 36) : Color.FromArgb(245, 245, 248);
        public override Color ImageMarginRevealedGradientBegin => _isDark ? Color.FromArgb(28, 30, 36) : Color.FromArgb(245, 245, 248);
        public override Color ImageMarginRevealedGradientMiddle => _isDark ? Color.FromArgb(28, 30, 36) : Color.FromArgb(245, 245, 248);
        public override Color ImageMarginRevealedGradientEnd => _isDark ? Color.FromArgb(28, 30, 36) : Color.FromArgb(245, 245, 248);

        // Separadores
        public override Color SeparatorDark => _isDark ? Color.FromArgb(50, 55, 65) : Color.FromArgb(215, 220, 225);
        public override Color SeparatorLight => _isDark ? Color.FromArgb(35, 38, 46) : Color.FromArgb(240, 242, 245);

        // Checkmarks
        public override Color CheckBackground => _isDark ? Color.FromArgb(16, 70, 115) : Color.FromArgb(180, 215, 255);
        public override Color CheckSelectedBackground => _isDark ? Color.FromArgb(0, 140, 230) : Color.FromArgb(150, 200, 255);
        public override Color CheckPressedBackground => _isDark ? Color.FromArgb(0, 140, 230) : Color.FromArgb(150, 200, 255);
        public override Color ButtonSelectedHighlight => _isDark ? Color.FromArgb(0, 122, 204) : Color.FromArgb(204, 232, 255);

        // Pressionado
        public override Color MenuItemPressedGradientBegin => _isDark ? Color.FromArgb(20, 22, 28) : Color.FromArgb(225, 228, 235);
        public override Color MenuItemPressedGradientEnd => _isDark ? Color.FromArgb(20, 22, 28) : Color.FromArgb(225, 228, 235);
    }

    public class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        private readonly bool _isDark;

        public DarkMenuRenderer(bool isDark) : base(new DarkMenuColorTable(isDark))
        {
            _isDark = isDark;
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
        {
            Color bg = _isDark ? Color.FromArgb(28, 30, 36) : Color.FromArgb(245, 245, 248);
            using (var brush = new SolidBrush(bg))
            {
                e.Graphics.FillRectangle(brush, e.AffectedBounds);
            }
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item == null) return;
            if (e.Item.Selected && e.Item.Enabled)
            {
                Color selColor = _isDark ? Color.FromArgb(0, 122, 204) : Color.FromArgb(204, 232, 255);
                using (var brush = new SolidBrush(selColor))
                {
                    Rectangle rect = new Rectangle(2, 0, e.Item.Width - 4, e.Item.Height);
                    e.Graphics.FillRectangle(brush, rect);
                }
            }
            else
            {
                base.OnRenderMenuItemBackground(e);
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            if (e.Item == null) return;

            Color textColor;
            if (!e.Item.Enabled)
            {
                textColor = _isDark ? Color.FromArgb(110, 115, 125) : Color.FromArgb(160, 165, 175);
            }
            else if (e.Item.Selected)
            {
                textColor = _isDark ? Color.White : Color.FromArgb(10, 20, 30);
            }
            else if (e.Item.ForeColor == Color.Red || e.Item.ForeColor == Color.FromArgb(255, 80, 80))
            {
                textColor = Color.FromArgb(255, 75, 75);
            }
            else if (e.Item.ForeColor != Color.Empty && e.Item.ForeColor != SystemColors.ControlText && e.Item.ForeColor != Color.Black)
            {
                textColor = e.Item.ForeColor;
            }
            else
            {
                textColor = _isDark ? Color.FromArgb(235, 235, 240) : Color.FromArgb(30, 35, 45);
            }

            TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
            TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, e.TextRectangle, textColor, flags);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            if (e.Item == null) return;
            e.ArrowColor = e.Item.Selected ? Color.White : (_isDark ? Color.FromArgb(200, 205, 215) : Color.FromArgb(60, 65, 75));
            base.OnRenderArrow(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            if (e.Item == null) return;

            Rectangle rect = e.ImageRectangle;
            if (rect.Width <= 0 || rect.Height <= 0)
            {
                rect = new Rectangle(4, (e.Item.Height - 16) / 2, 16, 16);
            }
            else
            {
                rect.Inflate(1, 1);
            }

            using (var brush = new SolidBrush(_isDark ? Color.FromArgb(0, 122, 204) : Color.FromArgb(200, 225, 255)))
            {
                e.Graphics.FillRectangle(brush, rect);
            }

            Color checkColor = _isDark ? Color.White : Color.FromArgb(0, 100, 180);
            using (var pen = new Pen(checkColor, 2f))
            {
                int cx = rect.X + rect.Width / 2;
                int cy = rect.Y + rect.Height / 2;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.DrawLines(pen, new Point[]
                {
                    new Point(cx - 4, cy),
                    new Point(cx - 1, cy + 3),
                    new Point(cx + 4, cy - 3)
                });
            }
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            Color sepColor = _isDark ? Color.FromArgb(50, 55, 65) : Color.FromArgb(220, 225, 230);
            using (var pen = new Pen(sepColor, 1f))
            {
                int y = e.Item.Height / 2;
                e.Graphics.DrawLine(pen, 8, y, e.Item.Width - 8, y);
            }
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            Color borderColor = _isDark ? Color.FromArgb(55, 60, 72) : Color.FromArgb(210, 215, 222);
            using (var pen = new Pen(borderColor, 1f))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            }
        }

        public static void ApplyTheme(ContextMenuStrip cms, bool isDark)
        {
            if (cms == null) return;
            cms.RenderMode = ToolStripRenderMode.Professional;
            cms.Renderer = new DarkMenuRenderer(isDark);
            Color bg = isDark ? Color.FromArgb(28, 30, 36) : Color.FromArgb(245, 245, 248);
            Color fg = isDark ? Color.White : Color.FromArgb(30, 35, 45);
            cms.BackColor = bg;
            cms.ForeColor = fg;

            ApplyThemeToItems(cms.Items, isDark);
        }

        public static void ApplyThemeToItems(ToolStripItemCollection items, bool isDark)
        {
            Color bg = isDark ? Color.FromArgb(28, 30, 36) : Color.FromArgb(245, 245, 248);
            Color fg = isDark ? Color.White : Color.FromArgb(30, 35, 45);

            foreach (ToolStripItem item in items)
            {
                if (item is ToolStripMenuItem menuItem)
                {
                    menuItem.BackColor = bg;
                    if (menuItem.ForeColor != Color.Red && menuItem.ForeColor != Color.FromArgb(255, 80, 80))
                    {
                        menuItem.ForeColor = fg;
                    }

                    if (menuItem.HasDropDownItems)
                    {
                        menuItem.DropDown.RenderMode = ToolStripRenderMode.Professional;
                        menuItem.DropDown.Renderer = new DarkMenuRenderer(isDark);
                        menuItem.DropDown.BackColor = bg;
                        menuItem.DropDown.ForeColor = fg;
                        ApplyThemeToItems(menuItem.DropDownItems, isDark);
                    }
                }
            }
        }
    }
}
