using System.IO;
using Master.Forms;
using Master.Models;
using Master.Services;

namespace Master.Controls;

internal sealed class DesktopCardsControl : UserControl
{
    private readonly ComboBox _cards = Combo(12, 22, 290);
    private readonly ComboBox _category = Combo(79, 54, 144);
    private readonly ComboBox _action = Combo(231, 54, 264);
    private readonly TextBox _title = new() { Bounds = new Rectangle(79, 23, 251, 23), MaxLength = 64 };
    private readonly TextBox _target = new() { Bounds = new Rectangle(79, 4, 264, 23), MaxLength = 2048 };
    private readonly ThemedCheckBox _enabled = new() { Text = "Exibir no desktop", AutoSize = true, Location = new Point(343, 24) };
    private readonly Label _interaction = new() { Bounds = new Rectangle(12, 86, 482, 30), AutoEllipsis = true };
    private readonly Label _status = new() { Bounds = new Rectangle(12, 203, 480, 35), AutoEllipsis = true };
    private readonly Panel _shortcutFields = new() { Bounds = new Rectangle(0, 113, 501, 65), BackColor = Color.Transparent };
    private readonly Button _remove;
    private readonly Button _appearance;
    private readonly Button _resetImage;
    private readonly ThemedScrollPanel _scroll = new();
    private readonly Dictionary<string, (DesktopCardConfig Card, DesktopCardForm Window)> _windows = new();
    private DesktopCardConfig? Selected => _cards.SelectedItem as DesktopCardConfig;
    private CardActionInfo? ActionInfo => _action.SelectedItem as CardActionInfo;
    private string? _image;
    private bool _binding;

    internal DesktopCardsControl()
    {
        Controls.Add(_scroll);
        var presets = new GroupBox { Text = "Presets de cards", Bounds = new Rectangle(4, 4, 507, 56) };
        Button(presets, "Áudio e mídia", 12, 20, 153, () => AddPreset(
            DesktopCardAction.Volume, DesktopCardAction.AudioDevices, DesktopCardAction.Mute, DesktopCardAction.PlayPause));
        Button(presets, "Rede e conexões", 177, 20, 153, () => AddPreset(DesktopCardAction.Wifi, DesktopCardAction.Bluetooth, DesktopCardAction.AirplaneMode));
        Button(presets, "Tela e energia", 342, 20, 153, () => AddPreset(DesktopCardAction.Brightness, DesktopCardAction.Project, DesktopCardAction.EnergySaver));
        var collection = new GroupBox { Text = "Cards no desktop", Bounds = new Rectangle(4, 68, 507, 83) };
        collection.Controls.Add(_cards);
        Button(collection, "Novo card", 311, 22, 94, NewCard);
        _remove = Button(collection, "Excluir", 413, 22, 82, Remove);
        _remove.Tag = "theme-fixed";
        _remove.FlatStyle = FlatStyle.Flat;
        _remove.BackColor = Color.FromArgb(50, 35, 35);
        _remove.ForeColor = Color.Salmon;
        Label(collection, "Arraste pelo puxador do card para posicionar.", 12, 54);
        _appearance = Button(collection, "Aparência…", 379, 50, 116, OpenAppearance);

        var editor = new GroupBox { Text = "Configurar card", Bounds = new Rectangle(4, 159, 507, 246) };
        Label(editor, "Nome", 12, 25);
        Label(editor, "Função", 12, 57);
        editor.Controls.AddRange([_title, _enabled, _category, _action, _interaction, _shortcutFields, _status]);
        _category.Items.AddRange(WindowsCardActions.Catalog.Select(item => item.Group).Distinct().Cast<object>().ToArray());
        Label(_shortcutFields, "Destino", 12, 6);
        _shortcutFields.Controls.Add(_target);
        Button(_shortcutFields, "Arquivo…", 350, 3, 76, ChooseTarget);
        Button(_shortcutFields, "Pasta…", 432, 3, 63, ChooseFolder);
        Button(_shortcutFields, "Aplicativos instalados…", 79, 34, 158, ChooseInstalledApp);
        Button(editor, "Escolher imagem…", 12, 178, 135, ChooseImage);
        _resetImage = Button(editor, "Ícone padrão", 157, 178, 100, () => { _image = null; _resetImage!.Enabled = false; });
        Button(editor, "Salvar card", 375, 178, 120, Save).Tag = "theme-primary";
        _scroll.Content.Size = new Size(512, editor.Bottom + 7);
        _scroll.Content.Controls.AddRange([presets, collection, editor]);

        _cards.SelectedIndexChanged += (_, _) => { if (!_binding) Bind(Selected); };
        _category.SelectedIndexChanged += (_, _) => { if (!_binding) PopulateActions(); };
        _action.SelectedIndexChanged += (_, _) => { if (!_binding) UpdateAction(); };
        Bind(null);
    }

    internal void Reload(string? id = null)
    {
        id ??= Selected?.Id;
        ReplaceList(id);
        SyncWindows();
    }

    private void ReplaceList(string? id)
    {
        var configs = JsonConfigService.Settings.DesktopCards;
        _binding = true;
        _cards.Items.Clear();
        foreach (var card in configs) _cards.Items.Add(card);
        _cards.SelectedIndex = id == null && configs.Count > 0 ? 0 : configs.FindIndex(card => card.Id == id);
        _binding = false;
        Bind(Selected);
    }

    private void Bind(DesktopCardConfig? card)
    {
        _binding = true;
        _title.Text = card?.Appearance.Title ?? "";
        _enabled.Checked = card?.Enabled != false;
        _target.Text = card?.Shortcut.Target ?? "";
        _image = card?.Shortcut.IconPng;
        var info = WindowsCardActions.Describe(card?.Action ?? DesktopCardAction.Volume);
        _category.SelectedItem = info.Group;
        _remove.Enabled = _appearance.Enabled = card != null;
        _binding = false;
        PopulateActions(info.Action);
        _status.Text = "";
    }

    private void PopulateActions(DesktopCardAction? selected = null)
    {
        _binding = true;
        _action.Items.Clear();
        foreach (var info in WindowsCardActions.Catalog.Where(info => info.Group == _category.SelectedItem as string))
            _action.Items.Add(info);
        if (_action.Items.Count > 0)
            _action.SelectedItem = selected.HasValue ? WindowsCardActions.Describe(selected.Value) : _action.Items[0];
        _binding = false;
        UpdateAction();
    }

    private void UpdateAction()
    {
        var info = ActionInfo;
        _shortcutFields.Visible = info?.Interaction == CardInteraction.Shortcut;
        _resetImage.Enabled = !string.IsNullOrEmpty(_image);
        _interaction.Text = info?.Interaction switch
        {
            CardInteraction.Shortcut => "Escolha um aplicativo, executável, pasta ou endereço HTTP(S).",
            CardInteraction.Slider when info.Action == DesktopCardAction.Volume => "Arraste o controle para cima ou para baixo para ajustar o volume.",
            CardInteraction.Slider => "Arraste para cima ou para baixo em monitores compatíveis.",
            CardInteraction.Toggle when info.Action is DesktopCardAction.Wifi or DesktopCardAction.Bluetooth =>
                "Liga ou desliga quando o Windows autoriza. Se indisponível, abre as Configurações.",
            CardInteraction.Toggle => "Altera a opção e mostra o estado no card.",
            CardInteraction.WindowsPanel => "Abre a interface do Windows para esta função.",
            _ => "Executa a função com um clique."
        };
    }

    private void NewCard()
    {
        if (_cards.SelectedIndex == -1) Bind(null);
        else _cards.SelectedIndex = -1;
        _title.Focus();
    }

    private void Save()
    {
        var info = ActionInfo;
        if (info == null) return;
        string target = _target.Text.Trim().Trim('"');
        if (info.Interaction == CardInteraction.Shortcut && !WindowsInstalledApps.IsTarget(target) && !ShortcutTargets.IsValid(target))
        {
            _status.Text = "Informe um endereço HTTP(S), executável, pasta ou atalho existente.";
            _target.Focus();
            return;
        }

        var card = Selected ?? CreateCard(info.Action);
        if (Selected == null) JsonConfigService.Settings.DesktopCards.Add(card);
        card.Action = info.Action;
        card.Enabled = _enabled.Checked;
        card.Appearance.Title = string.IsNullOrWhiteSpace(_title.Text) ? info.Title : _title.Text.Trim();
        card.Shortcut = new ShortcutBarItem { Name = card.Appearance.Title, Target = target, IconPng = _image };
        CloseWindow(card.Id);
        SaveSettings();
        Reload(card.Id);
        _status.Text = "Card salvo.";
    }

    private void Remove()
    {
        if (Selected is not { } card) return;
        var result = MessageBox.Show(this, $"Excluir o card “{card.Appearance.Title}”?", "Excluir card",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
        if (result != DialogResult.Yes) return;
        JsonConfigService.Settings.DesktopCards.Remove(card);
        CloseWindow(card.Id);
        SaveSettings();
        Reload();
    }

    private void AddPreset(params DesktopCardAction[] actions)
    {
        string? first = null;
        var cards = JsonConfigService.Settings.DesktopCards;
        foreach (var action in actions)
        {
            var card = cards.FirstOrDefault(candidate => candidate.Action == action);
            if (card == null)
            {
                card = CreateCard(action);
                cards.Add(card);
            }
            card.Enabled = true;
            first ??= card.Id;
        }
        SaveSettings();
        Reload(first);
        _status.Text = "Preset disponível no desktop.";
    }

    private static DesktopCardConfig CreateCard(DesktopCardAction action)
    {
        var card = new DesktopCardConfig { Action = action };
        card.Appearance.Title = WindowsCardActions.Describe(action).Title;
        if (WindowsCardActions.Describe(action).Interaction == CardInteraction.Slider)
        {
            card.Appearance.Width = 175;
            card.Appearance.Height = 136;
        }
        var area = Screen.PrimaryScreen?.WorkingArea ?? Screen.FromPoint(Cursor.Position).WorkingArea;
        var settings = JsonConfigService.Settings;
        var occupied = settings.DesktopCards.Where(candidate => candidate.Enabled).Select(candidate => candidate.Appearance)
            .Concat(settings.HudWidgets.Where(widget => widget.IsEnabled))
            .Select(widget => new Rectangle(widget.X, widget.Y, widget.Width, widget.Height))
            .Concat(settings.ShortcutBars.Where(bar => bar.IsEnabled).Select(bar => ShortcutBarForm.CalculateBounds(bar, area)))
            .ToArray();
        var bounds = new Rectangle(area.Left + 24, area.Top + 24, card.Appearance.Width, card.Appearance.Height);
        for (int y = area.Top + 24; y + bounds.Height < area.Bottom; y += 144)
        {
            for (int x = area.Left + 24; x + bounds.Width < area.Right; x += 157)
            {
                bounds.Location = new Point(x, y);
                if (occupied.Any(other => Rectangle.Inflate(other, 7, 7).IntersectsWith(bounds))) continue;
                card.Appearance.X = x;
                card.Appearance.Y = y;
                return card;
            }
        }

        card.Appearance.X = area.Left + 24;
        card.Appearance.Y = area.Top + 24;
        return card;
    }

    private void OpenAppearance()
    {
        if (Selected is not { } card) return;
        MasterForm.FormMaster?.EditDesktopCardAppearance(card, edited =>
        {
            if (!JsonConfigService.Settings.DesktopCards.Contains(card)) return;
            edited.X = card.Appearance.X;
            edited.Y = card.Appearance.Y;
            card.Appearance = edited;
            CloseWindow(card.Id);
            SaveSettings();
            Reload(card.Id);
        });
    }

    private void ChooseTarget()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Selecionar executável ou atalho",
            Filter = "Programas e atalhos|*.exe;*.lnk;*.url;*.appref-ms"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        _target.Text = dialog.FileName;
        if (string.IsNullOrWhiteSpace(_title.Text)) _title.Text = Path.GetFileNameWithoutExtension(dialog.FileName);
    }

    private void ChooseFolder()
    {
        using var dialog = new FolderBrowserDialog { Description = "Selecionar a pasta do card", ShowNewFolderButton = false };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        _target.Text = dialog.SelectedPath;
        if (string.IsNullOrWhiteSpace(_title.Text)) _title.Text = new DirectoryInfo(dialog.SelectedPath).Name;
    }

    private void ChooseInstalledApp()
    {
        IReadOnlyList<ShortcutBarItem> applications;
        try { applications = WindowsInstalledApps.List(); }
        catch (Exception ex) when (WindowsCardActions.IsWindowsError(ex) || ex is Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
        {
            _status.Text = "O Windows não retornou a lista de aplicativos.";
            return;
        }
        if (applications.Count == 0)
        {
            _status.Text = "Nenhum aplicativo encontrado pelo Windows.";
            return;
        }

        using var picker = new Form
        {
            Text = "Aplicativos instalados",
            ClientSize = new Size(380, 390),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            ShowInTaskbar = false,
            MinimizeBox = false,
            MaximizeBox = false
        };
        var search = new TextBox { Bounds = new Rectangle(12, 12, 356, 24), PlaceholderText = "Buscar aplicativo" };
        var results = new ListBox { Bounds = new Rectangle(12, 43, 356, 297), IntegralHeight = false };
        var apply = Button(picker, "Selecionar", 252, 351, 116, () => picker.DialogResult = DialogResult.OK);
        apply.Tag = "theme-primary";
        var cancel = Button(picker, "Cancelar", 142, 351, 102, () => picker.DialogResult = DialogResult.Cancel);
        picker.Controls.AddRange([search, results]);
        picker.AcceptButton = apply;
        picker.CancelButton = cancel;
        PanelTheme.Apply(picker);
        results.BackColor = PanelTheme.Input;
        results.ForeColor = PanelTheme.On(PanelTheme.Input);

        void Filter()
        {
            results.Items.Clear();
            results.Items.AddRange(applications.Where(app => app.Name.Contains(search.Text.Trim(),
                StringComparison.CurrentCultureIgnoreCase)).Cast<object>().ToArray());
            results.SelectedIndex = results.Items.Count > 0 ? 0 : -1;
            apply.Enabled = results.SelectedIndex >= 0;
        }

        search.TextChanged += (_, _) => Filter();
        results.DoubleClick += (_, _) => { if (results.SelectedIndex >= 0) picker.DialogResult = DialogResult.OK; };
        Filter();
        picker.ActiveControl = search;
        if (picker.ShowDialog(this) != DialogResult.OK || results.SelectedItem is not ShortcutBarItem item) return;
        _target.Text = item.Target;
        if (string.IsNullOrWhiteSpace(_title.Text)) _title.Text = item.Name;
    }

    private void ChooseImage()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Escolher imagem do card",
            Filter = "Imagens|*.png;*.ico;*.jpg;*.jpeg;*.bmp;*.gif"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            _image = ShortcutTargets.ImportImage(dialog.FileName);
            _resetImage.Enabled = true;
            _status.Text = "Imagem selecionada. Salve para aplicar.";
        }
        catch (Exception ex) when (WindowsCardActions.IsWindowsError(ex) || ex is OutOfMemoryException or System.Runtime.InteropServices.ExternalException)
        {
            _status.Text = "Não foi possível abrir a imagem selecionada.";
        }
    }

    private static void SaveSettings()
    {
        JsonConfigService.SaveSettings();
        ProfileManagerService.SaveCurrentToActiveProfile();
    }

    private void SyncWindows()
    {
        var enabled = JsonConfigService.Settings.DesktopCards.Where(card => card.Enabled).ToDictionary(card => card.Id);
        foreach (var entry in _windows.ToArray())
            if (!enabled.TryGetValue(entry.Key, out var card) || !ReferenceEquals(card, entry.Value.Card)) CloseWindow(entry.Key);

        foreach (var card in enabled.Values)
        {
            if (_windows.ContainsKey(card.Id)) continue;
            var window = new DesktopCardForm(card, positionChanged: SaveSettings, openSettings: () =>
            {
                MasterForm.FormMaster?.RestaurarForm();
                biblioteca._formSystem?.MenuSelect(SistemaMenu.DesktopShortcuts, "Área de Trabalho - Tarefas e atalhos");
                biblioteca._formSystem?.SelectDesktopCard(card.Id);
            });
            var placement = DesktopCardForm.Place(card.Appearance);
            window.ApplyConfig(card.Appearance, placement);
            _windows.Add(card.Id, (card, window));
            window.Show();
            if (window.Bounds != placement) window.ApplyConfig(card.Appearance, placement);
        }
    }

    private void CloseWindow(string id)
    {
        if (_windows.Remove(id, out var entry)) entry.Window.Dispose();
    }

    private static ComboBox Combo(int x, int y, int width) => new()
    {
        Location = new Point(x, y), Width = width, DropDownStyle = ComboBoxStyle.DropDownList, DropDownWidth = width
    };

    private static void Label(Control parent, string text, int x, int y) =>
        parent.Controls.Add(new Label { Text = text, AutoSize = true, Location = new Point(x, y) });

    private static Button Button(Control parent, string text, int x, int y, int width, Action handler)
    {
        var button = new Button { Text = text, Bounds = new Rectangle(x, y, width, 24), Cursor = Cursors.Hand };
        button.Click += (_, _) => handler();
        parent.Controls.Add(button);
        return button;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (var entry in _windows.Values) entry.Window.Dispose();
            _windows.Clear();
        }
        base.Dispose(disposing);
    }
}
