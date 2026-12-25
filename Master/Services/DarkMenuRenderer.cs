using Master.Controls;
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

        public override Color ToolStripDropDownBackground => PanelTheme.Form;
        public override Color MenuBorder => PanelTheme.Outline;
        public override Color MenuItemBorder => Color.Transparent;

        // Hover / Seleção
        public override Color MenuItemSelected => PanelTheme.Accent;
        public override Color MenuItemSelectedGradientBegin => PanelTheme.Accent;
        public override Color MenuItemSelectedGradientEnd => PanelTheme.Accent;

        // Barra e Menus
        public override Color MenuStripGradientBegin => PanelTheme.Form;
        public override Color MenuStripGradientEnd => PanelTheme.Form;

        // Coluna de Imagem / Check (Gutter) - mesma cor do fundo para efeito contínuo e moderno
        public override Color ImageMarginGradientBegin => PanelTheme.Form;
        public override Color ImageMarginGradientMiddle => PanelTheme.Form;
        public override Color ImageMarginGradientEnd => PanelTheme.Form;
        public override Color ImageMarginRevealedGradientBegin => PanelTheme.Form;
        public override Color ImageMarginRevealedGradientMiddle => PanelTheme.Form;
        public override Color ImageMarginRevealedGradientEnd => PanelTheme.Form;

        // Separadores
        public override Color SeparatorDark => PanelTheme.Outline;
        public override Color SeparatorLight => PanelTheme.Surface;

        // Checkmarks
        public override Color CheckBackground => PanelTheme.Accent;
        public override Color CheckSelectedBackground => PanelTheme.Accent;
        public override Color CheckPressedBackground => PanelTheme.Accent;
        public override Color ButtonSelectedHighlight => PanelTheme.Accent;

        // Pressionado
        public override Color MenuItemPressedGradientBegin => PanelTheme.Button;
        public override Color MenuItemPressedGradientEnd => PanelTheme.Button;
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
            Color bg = PanelTheme.Form;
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
                Color selColor = PanelTheme.Accent;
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
                textColor = PanelTheme.Mix(PanelTheme.Text, PanelTheme.Form, .52f);
            }
            else if (e.Item.Selected)
            {
                textColor = PanelTheme.On(PanelTheme.Accent);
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
                textColor = PanelTheme.Text;
            }

            TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
            TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, e.TextRectangle, textColor, flags);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            if (e.Item == null) return;
            e.ArrowColor = e.Item.Selected ? PanelTheme.On(PanelTheme.Accent) : PanelTheme.Icon;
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

            using (var brush = new SolidBrush(PanelTheme.Accent))
            {
                e.Graphics.FillRectangle(brush, rect);
            }

            Color checkColor = PanelTheme.On(PanelTheme.Accent);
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
            Color bg = PanelTheme.Form;
            Color fg = PanelTheme.Text;
            cms.BackColor = bg;
            cms.ForeColor = fg;

            ApplyThemeToItems(cms.Items, isDark);
        }

        public static void ApplyThemeToItems(ToolStripItemCollection items, bool isDark)
        {
            Color bg = PanelTheme.Form;
            Color fg = PanelTheme.Text;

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
