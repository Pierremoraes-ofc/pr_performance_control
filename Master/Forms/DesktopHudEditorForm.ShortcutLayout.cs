using System.IO;
using System.Runtime.InteropServices;
using Master.Controls;
using Master.Models;
using Master.Services;

namespace Master.Forms;

public partial class DesktopHudEditorForm
{
    private Panel _shortcutLayoutPanel = null!;
    private ThemedScrollPanel _shortcutLayoutScroll = null!;
    private ComboBox _shortcutMonitor = null!;
    private ComboBox _shortcutEdge = null!;
    private ComboBox _shortcutAlignment = null!;
    private NumericUpDown _shortcutIconSize = null!;
    private NumericUpDown _shortcutMargin = null!;
    private CheckBox _shortcutMagnify = null!;
    private NumericUpDown _shortcutMagnification = null!;
    private CheckBox _shortcutMagnifyOutside = null!;
    private ComboBox _shortcutIconItem = null!;
    private Button _shortcutBrowseIcon = null!;
    private Button _shortcutResetIcon = null!;
    private bool _bindingShortcutLayout;

    private sealed record ShortcutMonitorOption(string DeviceName, string Label)
    {
        public override string ToString() => Label;
    }

    private void BuildShortcutLayoutTab()
    {
        _shortcutLayoutPanel = new Panel { Dock = DockStyle.Fill, Visible = false };
        _pnlTabContainer.Controls.Add(_shortcutLayoutPanel);
        _shortcutLayoutScroll = AddEditorScroll(_shortcutLayoutPanel, 205);
        var content = _shortcutLayoutScroll.Content;

        void Label(string text, int x, int y) =>
            content.Controls.Add(new Label { Text = text, AutoSize = true, Location = new Point(x, y) });

        ComboBox Combo(string name, int x, int y, int width)
        {
            var combo = new ComboBox
            {
                AccessibleName = name, DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(x, y), Width = width
            };
            content.Controls.Add(combo);
            return combo;
        }

        NumericUpDown Number(string name, int x, int y, int width, int min, int max)
        {
            var number = new NumericUpDown
            {
                AccessibleName = name, Location = new Point(x, y), Width = width,
                Minimum = min, Maximum = max
            };
            number.ValueChanged += (_, _) => UpdateShortcutLayout();
            content.Controls.Add(number);
            return number;
        }

        Button Button(string text, int x, int y, int width, Action click)
        {
            var button = new Button { Text = text, Location = new Point(x, y), Size = new Size(width, 25) };
            button.Click += (_, _) => click();
            content.Controls.Add(button);
            return button;
        }

        Label("Monitor", 10, 5);
        _shortcutMonitor = Combo("Monitor", 10, 29, 175);
        Label("Borda", 195, 5);
        _shortcutEdge = Combo("Borda", 195, 29, 106);
        _shortcutEdge.Items.AddRange(["Inferior", "Superior", "Esquerda", "Direita"]);
        Label("Alinhamento", 311, 5);
        _shortcutAlignment = Combo("Alinhamento", 311, 29, 131);

        Label("Ícone (px)", 10, 61);
        _shortcutIconSize = Number("Tamanho do ícone em pixels", 93, 58, 66, 24, 72);
        Label("Margem (px)", 195, 61);
        _shortcutMargin = Number("Margem em pixels", 300, 58, 72, 0, 160);

        _shortcutMagnify = CreateCheck("Ampliar ícones ao passar o mouse", false, 10, 90, _ => UpdateShortcutLayout());
        Label("Aumento (%)", 282, 92);
        _shortcutMagnification = Number("Aumento em porcentagem", 370, 88, 72, 0, ShortcutBarConfig.MaximumIconMagnificationPercent);
        _shortcutMagnifyOutside = CreateCheck("Ampliar para fora da barra", true, 10, 116, _ => UpdateShortcutLayout(),
            "Leva o ícone na direção do centro da tela. Desmarque para ampliar dentro da barra, com espaço reservado.");
        content.Controls.AddRange([_shortcutMagnify, _shortcutMagnifyOutside]);

        Label("Imagem do atalho", 10, 146);
        _shortcutIconItem = Combo("Atalho para personalizar a imagem", 10, 174, 204);
        _shortcutBrowseIcon = Button("Escolher imagem…", 222, 172, 125, BrowseShortcutIcon);
        _shortcutResetIcon = Button("Ícone padrão", 353, 172, 89, () => SetShortcutIcon(null));

        _shortcutMonitor.SelectedIndexChanged += (_, _) => UpdateShortcutLayout();
        _shortcutEdge.SelectedIndexChanged += (_, _) =>
        {
            if (_bindingShortcutLayout || _shortcutEdge.SelectedIndex < 0) return;
            _bindingShortcutLayout = true;
            SetShortcutAlignment((ShortcutBarEdge)_shortcutEdge.SelectedIndex, _shortcutAlignment.SelectedIndex);
            _bindingShortcutLayout = false;
            UpdateShortcutLayout();
        };
        _shortcutAlignment.SelectedIndexChanged += (_, _) => UpdateShortcutLayout();
        _shortcutIconItem.SelectedIndexChanged += (_, _) => UpdateShortcutIconButtons();
    }

    private void BindShortcutLayout()
    {
        if (_shortcutBar is not { } bar) return;

        _bindingShortcutLayout = true;
        _shortcutLayoutScroll.SetOffset(0);
        _shortcutMonitor.Items.Clear();
        _shortcutMonitor.Items.Add(new ShortcutMonitorOption("", "Monitor principal"));
        var screens = Screen.AllScreens;
        foreach (var screen in screens)
        {
            var name = screen.DeviceName.Split('\\').Last();
            _shortcutMonitor.Items.Add(new ShortcutMonitorOption(screen.DeviceName,
                $"{name} ({screen.Bounds.Width} × {screen.Bounds.Height})"));
        }
        var monitor = _shortcutMonitor.Items.OfType<ShortcutMonitorOption>()
            .FirstOrDefault(option => string.Equals(option.DeviceName, bar.Monitor, StringComparison.OrdinalIgnoreCase));
        if (monitor == null && !string.IsNullOrEmpty(bar.Monitor))
        {
            monitor = new ShortcutMonitorOption(bar.Monitor, "Monitor indisponível");
            _shortcutMonitor.Items.Add(monitor);
        }
        _shortcutMonitor.SelectedItem = monitor ?? _shortcutMonitor.Items[0];
        _shortcutEdge.SelectedIndex = Math.Clamp((int)bar.Edge, 0, _shortcutEdge.Items.Count - 1);
        SetShortcutAlignment((ShortcutBarEdge)_shortcutEdge.SelectedIndex, (int)bar.Alignment);
        _shortcutIconSize.Value = Math.Clamp(bar.IconSize, _shortcutIconSize.Minimum, _shortcutIconSize.Maximum);
        _shortcutMargin.Value = Math.Clamp(bar.Margin, _shortcutMargin.Minimum, _shortcutMargin.Maximum);
        _shortcutMagnification.Value = Math.Clamp(bar.IconMagnificationPercent, _shortcutMagnification.Minimum, _shortcutMagnification.Maximum);
        _shortcutMagnify.Checked = bar.MagnifyIcons;
        _shortcutMagnifyOutside.Checked = bar.MagnifyOutsideBar;
        _shortcutIconItem.Items.Clear();
        foreach (var item in bar.Items) _shortcutIconItem.Items.Add(item);
        if (bar.Items.Count > 0) _shortcutIconItem.SelectedIndex = 0;
        _shortcutIconItem.Enabled = bar.Items.Count > 0;
        _bindingShortcutLayout = false;
        UpdateShortcutLayout();
        UpdateShortcutIconButtons();
    }

    private void SetShortcutAlignment(ShortcutBarEdge edge, int index)
    {
        _shortcutAlignment.Items.Clear();
        _shortcutAlignment.Items.AddRange(edge is ShortcutBarEdge.Left or ShortcutBarEdge.Right
            ? ["Em cima", "Centro", "Embaixo"]
            : ["À esquerda", "Centro", "À direita"]);
        _shortcutAlignment.SelectedIndex = Math.Clamp(index, 0, _shortcutAlignment.Items.Count - 1);
    }

    private void UpdateShortcutLayout()
    {
        if (_bindingShortcutLayout || _shortcutBar is not { } bar) return;

        bar.Monitor = (_shortcutMonitor.SelectedItem as ShortcutMonitorOption)?.DeviceName ?? "";
        bar.Edge = (ShortcutBarEdge)_shortcutEdge.SelectedIndex;
        bar.Alignment = (ShortcutBarAlignment)_shortcutAlignment.SelectedIndex;
        bar.IconSize = (int)_shortcutIconSize.Value;
        bar.Margin = (int)_shortcutMargin.Value;
        bar.MagnifyIcons = _shortcutMagnify.Checked;
        bar.MagnifyOutsideBar = _shortcutMagnifyOutside.Checked;
        bar.IconMagnificationPercent = (int)_shortcutMagnification.Value;
        _shortcutMagnification.Enabled = _shortcutMagnifyOutside.Enabled = bar.MagnifyIcons;
        _pnlPreview.Invalidate();
    }

    private void UpdateShortcutIconButtons()
    {
        var item = _shortcutIconItem.SelectedItem as ShortcutBarItem;
        _shortcutBrowseIcon.Enabled = item != null;
        _shortcutResetIcon.Enabled = !string.IsNullOrEmpty(item?.IconPng);
    }

    private void BrowseShortcutIcon()
    {
        if (_shortcutIconItem.SelectedItem is not ShortcutBarItem) return;
        using var dialog = new OpenFileDialog
        {
            Title = "Escolher imagem do atalho",
            Filter = "Imagens (*.png;*.ico;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.ico;*.jpg;*.jpeg;*.bmp;*.gif"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            SetShortcutIcon(ShortcutTargets.ImportImage(dialog.FileName));
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or ExternalException or OutOfMemoryException)
        {
            MessageBox.Show(this, "Não foi possível carregar a imagem selecionada.", dialog.Title,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void SetShortcutIcon(string? image)
    {
        if (_shortcutIconItem.SelectedItem is not ShortcutBarItem item) return;
        item.IconPng = image;
        UpdateShortcutIconButtons();
        if (_previewWidget is ShortcutBarForm preview) preview.LoadIcons();
        _pnlPreview.Invalidate();
    }
}
