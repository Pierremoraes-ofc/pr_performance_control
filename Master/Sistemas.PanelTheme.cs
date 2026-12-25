using Master.Controls;
using Master.Services;

namespace Master;

public partial class Sistemas
{
    private readonly List<Action> _themeSwatches = new();
    private static string ThemeHex(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    private void BuildPanelThemeSettings()
    {
        groupBox2.Height = 223;
        groupBox1.Top = 229;
        groupBox1.Height = 161;
        label_color_style.Top = 12;

        void Row(string label, int row, Func<Color> get, Action<string> set, Action? reset = null)
        {
            int y = 29 + row * 23;
            var swatch = new Button
            {
                Location = new Point(9, y), Size = new Size(18, 18), FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false, AccessibleName = label, Cursor = Cursors.Hand, Tag = "theme-fixed"
            };
            var caption = new Label { Text = label, Location = new Point(34, y + 2), AutoSize = true };
            groupBox2.Controls.AddRange([swatch, caption]);
            _themeSwatches.Add(() =>
            {
                swatch.BackColor = get();
                swatch.FlatAppearance.BorderColor = PanelTheme.On(swatch.BackColor);
            });
            void Apply()
            {
                JsonConfigService.SaveSettings();
                MasterForm.FormMaster?.SyncDesin();
                DesktopHudManager.InvalidateAll();
            }
            swatch.Click += (_, _) =>
            {
                using var picker = new ColorDialog { Color = get(), FullOpen = true };
                if (picker.ShowDialog(this) != DialogResult.OK) return;
                set(ThemeHex(picker.Color));
                Apply();
            };
            if (reset != null)
            {
                var menu = new ContextMenuStrip();
                menu.Items.Add("Restaurar cor padrão", null, (_, _) => { reset(); Apply(); });
                menu.Opening += (_, _) => DarkMenuRenderer.ApplyTheme(menu, PanelTheme.IsDark);
                swatch.ContextMenuStrip = menu;
                swatch.Disposed += (_, _) => menu.Dispose();
            }
        }

        Row("Fundo dos formulários", 0, () => PanelTheme.Form, hex => PanelTheme.Custom.Form = hex, () => PanelTheme.Custom.Form = null);
        Row("Botões", 1, () => PanelTheme.Button, hex => PanelTheme.Custom.Button = hex, () => PanelTheme.Custom.Button = null);
        Row("Destaque", 2, () => PanelTheme.Accent, hex => PanelTheme.Custom.Accent = hex, () => PanelTheme.Custom.Accent = null);
        Row("Texto", 3, () => PanelTheme.Text, hex => PanelTheme.Custom.Text = hex, () => PanelTheme.Custom.Text = null);
        Row("Ícones", 4, () => PanelTheme.Icon, hex => PanelTheme.Custom.Icon = hex, () => PanelTheme.Custom.Icon = null);
        Row("Barra de rolagem", 5, () => PanelTheme.Scrollbar, hex => PanelTheme.Custom.Scrollbar = hex, () => PanelTheme.Custom.Scrollbar = null);
        Row("Borda externa", 6, () => biblioteca.borderColor, hex =>
        {
            biblioteca.borderColor = ColorTranslator.FromHtml(hex);
            JsonConfigService.Settings.BorderColorHex = hex;
        });
        Row("Fundo externo", 7, () => biblioteca.BackgroundColor, hex =>
        {
            biblioteca.BackgroundColor = ColorTranslator.FromHtml(hex);
            JsonConfigService.Settings.BackgroundColorHex = hex;
        });
    }
}
