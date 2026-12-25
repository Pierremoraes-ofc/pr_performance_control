using FontAwesome.Sharp;
using Master.Controls;
using Master.Models;
using Master.Services;

namespace Master.Forms;

internal sealed partial class AuxiliaryTaskbarEditor
{
    private static readonly (IconChar Icon, string Name)[] CommonIcons =
    [
        (IconChar.Music, "Música"), (IconChar.Play, "Reproduzir"), (IconChar.Pause, "Pausar"), (IconChar.Stop, "Parar"),
        (IconChar.StepBackward, "Faixa anterior"), (IconChar.StepForward, "Próxima faixa"), (IconChar.WaveSquare, "Barra Wave"),
        (IconChar.Headphones, "Fones"), (IconChar.Microchip, "Processador"), (IconChar.Desktop, "GPU ou monitor"),
        (IconChar.Memory, "Memória RAM"), (IconChar.Fan, "Ventoinha"), (IconChar.Hdd, "Discos"), (IconChar.NetworkWired, "Ethernet"),
        (IconChar.Wifi, "Wi-Fi"), (IconChar.Server, "Motherboard"), (IconChar.ChartLine, "Gráfico de linha"),
        (IconChar.ChartBar, "Gráfico de barras"), (IconChar.BatteryHalf, "Bateria"), (IconChar.Bolt, "Energia"),
        (IconChar.Plug, "Tomada"), (IconChar.CloudSun, "Clima"), (IconChar.Sun, "Sol"), (IconChar.CloudRain, "Chuva"),
        (IconChar.Clock, "Relógio"), (IconChar.Calendar, "Calendário"), (IconChar.Star, "Favoritos"),
        (IconChar.History, "Recentes"), (IconChar.Gamepad, "Jogos"), (IconChar.ThLarge, "Aplicativos"),
        (IconChar.WindowRestore, "Janelas abertas"), (IconChar.PowerOff, "Sistema"), (IconChar.Cog, "Configurações"),
        (IconChar.FolderOpen, "Pasta"), (IconChar.Link, "Atalho"), (IconChar.List, "Menu"),
        (IconChar.InfoCircle, "Informações"), (IconChar.Tools, "Ferramentas"), (IconChar.Lock, "Bloqueio"),
        (IconChar.Moon, "Suspensão"), (IconChar.Image, "Imagem"), (IconChar.VolumeUp, "Volume")
    ];

    private void IconGallery(Control page, AuxiliaryTaskbarItem item, int index)
    {
        var search = new TextBox { PlaceholderText = "Buscar ícones do Performance Control" };
        Field(page, "Ícones internos", search, LeftField, 6, 428);
        var current = new Label { Location = new Point(LeftField, 49), Width = 428, Height = 25, TextAlign = ContentAlignment.MiddleLeft };
        page.Controls.Add(current);
        Button(page, "Ícone padrão", LeftField, 77, 133, () =>
        {
            item.BuiltInIcon = null;
            item.IconPng = null;
            ShowItem(item, index, 2);
        });
        Button(page, "Importar imagem…", 154, 77, 157, () =>
        {
            if (!ChooseIcon(this, item)) return;
            ShowItem(item, index, 2);
        });
        var grid = new FlowLayoutPanel { Bounds = new Rectangle(LeftField, 117, 428, 0), Padding = new Padding(0, 2, 0, 2) };
        page.Controls.Add(grid);
        var icons = CommonIcons
            .Concat(WindowsCardActions.Catalog.Select(action => (action.Icon, action.Title)))
            .Where(entry => entry.Item1 != IconChar.None).DistinctBy(entry => entry.Item1).ToArray();
        search.TextChanged += (_, _) => UpdateGrid();
        UpdateGrid();

        void UpdateGrid()
        {
            string query = search.Text.Trim();
            var choices = icons.Where(icon => System.Globalization.CultureInfo.CurrentCulture.CompareInfo.IndexOf(
                icon.Item2, query, System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0 ||
                icon.Item1.ToString().Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
            grid.SuspendLayout();
            DisposeChildren(grid);
            foreach (var (icon, label) in choices)
            {
                var button = new IconButton
                {
                    Size = new Size(46, 39), Margin = new Padding(3), IconChar = icon, IconSize = 20, Cursor = Cursors.Hand,
                    AccessibleName = label, Tag = item.BuiltInIcon == (int)icon ? "theme-primary" : null
                };
                _iconTips.SetToolTip(button, label);
                button.Disposed += (_, _) => { if (!IsDisposed && !Disposing) _iconTips.SetToolTip(button, null); };
                button.Click += (_, _) =>
                {
                    item.IconPng = null;
                    item.BuiltInIcon = (int)icon;
                    foreach (IconButton other in grid.Controls)
                    {
                        bool selected = other == button;
                        other.Tag = selected ? "theme-primary" : null;
                        PanelTheme.StyleButton(other, selected);
                    }
                    UpdateLabel();
                };
                grid.Controls.Add(button);
                PanelTheme.Apply(button);
            }
            grid.Height = Math.Max(37, ((choices.Length + 7) / 8) * 45 + 5);
            grid.ResumeLayout();
            page.Height = grid.Bottom + 14;
            UpdateLabel();
        }

        void UpdateLabel()
        {
            string? label = icons.FirstOrDefault(icon => (int)icon.Item1 == item.BuiltInIcon).Item2;
            current.Text = item.IconPng != null ? "Selecionado: imagem importada" : $"Selecionado: {label ?? "ícone padrão do item"}";
        }
    }
}
