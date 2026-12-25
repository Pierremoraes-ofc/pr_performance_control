using System.ComponentModel;
using System.IO;
using Master.Forms;
using Master.Models;
using Master.Services;

namespace Master.Controls;

internal sealed class ShortcutBarsControl : UserControl
{
    private readonly DesktopCardsControl _desktopCards = new() { Dock = DockStyle.Fill, Visible = false };
    private readonly AuxiliaryTaskbarsControl _taskbars = new() { Dock = DockStyle.Fill, Visible = false };
    private readonly ThemedScrollPanel _barsPage = new();
    private readonly Button _barsTab;
    private readonly Button _cardsTab;
    private readonly Button _taskbarsTab;
    private int _page;
    private readonly ComboBox _bars = Selector(12, 24, 270);
    private readonly CheckBox _enabled = new ThemedCheckBox { Text = "Exibir barra", AutoSize = true, Location = new Point(12, 56) };
    private readonly ComboBox _items = Selector(12, 23, 374);
    private readonly TextBox _itemName = new() { Location = new Point(83, 64), Width = 416, MaxLength = 80 };
    private readonly TextBox _target = new() { Location = new Point(83, 100), Width = 253, MaxLength = 2048 };
    private readonly Label _status = new() { Location = new Point(12, 193), Size = new Size(485, 36), AutoEllipsis = true };
    private readonly Button _save;
    private readonly Button _removeItem;
    private readonly Button _previous;
    private readonly Button _next;
    private readonly Button _removeBar;
    private readonly Button _appearance;
    private readonly TextBox _barName = new() { Location = new Point(188, 54), Width = 202, MaxLength = 50 };
    private readonly GroupBox _shortcutGroup;
    private readonly Dictionary<string, ShortcutBarForm> _windows = new();
    private readonly System.Windows.Forms.Timer _monitorTimer = new() { Interval = 1200 };
    private bool _binding;
    private bool _isNewShortcut = true;

    private ShortcutBarConfig? Current => _bars.SelectedItem as ShortcutBarConfig;
    private ShortcutBarItem? SelectedItem => _items.SelectedItem as ShortcutBarItem;

    internal ShortcutBarsControl()
    {
        var tabRow = new Panel { Dock = DockStyle.Top, Height = 35 };
        _barsTab = AddButton(tabRow, "Barras de atalhos", 4, 3, 164, () => SwitchPage(0));
        _cardsTab = AddButton(tabRow, "Cards do desktop", 172, 3, 164, () => SwitchPage(1));
        _taskbarsTab = AddButton(tabRow, "Barras auxiliares", 340, 3, 169, () => SwitchPage(2));
        var pages = new Panel { Dock = DockStyle.Fill };
        pages.Controls.AddRange([_barsPage, _desktopCards, _taskbars]);
        Controls.Add(pages);
        Controls.Add(tabRow);
        var scroll = _barsPage;

        var presets = new GroupBox { Text = "Presets rápidos", Bounds = new Rectangle(4, 4, 507, 51) };
        AddButton(presets, "Essenciais do Windows", 12, 18, 235, CreateWindowsEssentials);
        AddButton(presets, "Ferramentas do Windows", 256, 18, 243, CreateWindowsTools);

        var layout = new GroupBox { Text = "Barras de atalhos", Bounds = new Rectangle(4, 61, 507, 89) };
        _removeBar = AddButton(layout, "Excluir", 399, 23, 100, RemoveBar);
        _removeBar.Tag = "theme-fixed";
        _removeBar.BackColor = Color.FromArgb(50, 35, 35);
        _removeBar.ForeColor = Color.Salmon;
        var newBar = AddButton(layout, "Nova barra", 291, 23, 103, NewBar);
        newBar.Tag = "theme-primary";
        _appearance = AddButton(layout, "Configurar…", 399, 53, 100, OpenAppearance);
        AddLabel(layout, "Nome", 148, 58);
        layout.Controls.AddRange([_bars, _enabled, _barName]);

        _shortcutGroup = new GroupBox { Text = "Atalhos da barra", Bounds = new Rectangle(4, layout.Bottom + 8, 507, 235) };
        AddButton(_shortcutGroup, "Novo atalho", 399, 22, 100, NewShortcut);
        AddLabel(_shortcutGroup, "Nome", 12, 68);
        AddLabel(_shortcutGroup, "Destino", 12, 104);
        AddButton(_shortcutGroup, "Arquivo…", 342, 99, 81, BrowseTarget);
        AddButton(_shortcutGroup, "Pasta…", 426, 99, 73, BrowseFolder);
        _previous = AddButton(_shortcutGroup, "← Anterior", 292, 139, 95, () => MoveItem(-1));
        _next = AddButton(_shortcutGroup, "Próximo →", 395, 139, 104, () => MoveItem(1));
        _removeItem = AddButton(_shortcutGroup, "Remover atalho", 12, 139, 132, RemoveShortcut);
        _save = AddButton(_shortcutGroup, "Salvar atalho", 361, 170, 138, SaveShortcut);
        _save.Tag = "theme-primary";
        _status.Text = "Use um executável, um atalho do Windows, uma pasta ou um endereço HTTP(S).";
        _shortcutGroup.Controls.AddRange([_items, _itemName, _target, _status]);
        scroll.Content.Size = new Size(512, _shortcutGroup.Bottom + 6);
        scroll.Content.Controls.AddRange([presets, layout, _shortcutGroup]);

        _bars.SelectedIndexChanged += (_, _) => { if (!_binding) BindBar(); };
        _items.SelectedIndexChanged += (_, _) => { if (!_binding) BindShortcut(); };
        _enabled.CheckedChanged += (_, _) =>
        {
            if (_binding || Current is not { } bar) return;
            bar.IsEnabled = _enabled.Checked;
            SaveBars();
        };
        _barName.Validated += (_, _) =>
        {
            if (_binding || Current is not { } bar) return;
            string name = _barName.Text.Trim();
            if (name.Length == 0 || name == bar.Name) { _barName.Text = bar.Name; return; }
            bar.Name = name;
            _binding = true;
            int index = _bars.SelectedIndex;
            _bars.Items[index] = bar;
            _bars.SelectedIndex = index;
            _binding = false;
            SaveBars();
        };
        _monitorTimer.Tick += (_, _) =>
        {
            foreach (var window in _windows.Values) window.RefreshPlacement();
        };
        ApplyTheme();
    }

    private static ComboBox Selector(int x, int y, int width) => new()
    {
        Location = new Point(x, y), Width = width, DropDownStyle = ComboBoxStyle.DropDownList
    };

    private static void AddLabel(Control parent, string text, int x, int y) =>
        parent.Controls.Add(new Label { Text = text, AutoSize = true, Location = new Point(x, y) });

    private static Button AddButton(Control parent, string text, int x, int y, int width, Action click)
    {
        var button = new Button { Text = text, Location = new Point(x, y), Size = new Size(width, 24), Cursor = Cursors.Hand, FlatStyle = FlatStyle.Flat };
        button.Click += (_, _) => click();
        parent.Controls.Add(button);
        return button;
    }

    public void Reload(string? select = null)
    {
        select ??= Current?.Id;
        _binding = true;
        _bars.Items.Clear();
        foreach (var bar in JsonConfigService.Settings.ShortcutBars)
            _bars.Items.Add(bar);
        int index = JsonConfigService.Settings.ShortcutBars.FindIndex(bar => bar.Id == select);
        _bars.SelectedIndex = index >= 0 ? index : _bars.Items.Count == 0 ? -1 : 0;
        _binding = false;
        BindBar();
        SyncWindows();
        _desktopCards.Reload();
        _taskbars.Reload();
    }

    internal void SelectCard(string id)
    {
        SwitchPage(1);
        _desktopCards.Reload(id);
    }

    internal void SelectBar(string id)
    {
        SwitchPage(0);
        Reload(id);
    }

    private void SwitchPage(int page)
    {
        if (page != 2) MasterForm.FormMaster?.CloseAuxiliaryTaskbarEditor();
        _page = page;
        _barsPage.Visible = page == 0;
        _desktopCards.Visible = page == 1;
        _taskbars.Visible = page == 2;
        PanelTheme.StyleButton(_barsTab, page == 0);
        PanelTheme.StyleButton(_cardsTab, page == 1);
        PanelTheme.StyleButton(_taskbarsTab, page == 2);
    }

    private void BindBar()
    {
        var bar = Current;
        _binding = true;
        _enabled.Checked = bar?.IsEnabled == true;
        _barName.Text = bar?.Name ?? "";
        foreach (var control in new Control[] { _enabled, _barName, _removeBar, _appearance, _shortcutGroup })
            control.Enabled = bar != null;
        _binding = false;
        RefreshItems();
    }

    private void NewBar() => CreateBar("Barra", ShortcutBarEdge.Bottom,
        [("Explorador de Arquivos", "explorer.exe")]);

    private void CreateWindowsEssentials() => CreateBar("Essenciais do Windows", ShortcutBarEdge.Bottom,
        [
            ("Explorador de Arquivos", "explorer.exe"),
            ("Bloco de Notas", "notepad.exe"),
            ("Calculadora", "calc.exe"),
            ("Paint", "mspaint.exe")
        ]);

    private void CreateWindowsTools() => CreateBar("Ferramentas do Windows", ShortcutBarEdge.Right,
        [
            ("Gerenciador de Tarefas", "Taskmgr.exe"),
            ("Painel de Controle", "control.exe"),
            ("Prompt de Comando", "cmd.exe"),
            ("Ferramenta de Captura", "SnippingTool.exe")
        ]);

    private void CreateBar(string name, ShortcutBarEdge edge, (string Label, string Executable)[] apps)
    {
        var bars = JsonConfigService.Settings.ShortcutBars;
        bool manual = name == "Barra";
        string uniqueName = manual ? "Barra 1" : name;
        for (int suffix = manual ? 2 : 1; bars.Any(bar => bar.Name == uniqueName); suffix++)
            uniqueName = $"{name} {suffix}";

        var bar = new ShortcutBarConfig { Name = uniqueName, Edge = edge };
        string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        string system = Environment.SystemDirectory;
        foreach (var (label, executable) in apps)
        {
            string target = Path.Combine(system, executable);
            if (!File.Exists(target)) target = Path.Combine(windows, executable);
            if (File.Exists(target)) bar.Items.Add(new ShortcutBarItem { Name = label, Target = target });
        }

        bars.Add(bar);
        SaveBars();
        Reload(bar.Id);
        if (bar.Items.Count == 0)
            SetStatus("Barra criada. Use Adicionar atalho para escolher um aplicativo.");
    }

    private void RemoveBar()
    {
        if (Current is not { } bar) return;
        if (MessageBox.Show(this, $"Excluir {bar.Name} e os atalhos dessa barra?", "Excluir barra", MessageBoxButtons.YesNo,
            MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        MasterForm.FormMaster?.SetWidgetEditorVisible(false);
        JsonConfigService.Settings.ShortcutBars.Remove(bar);
        SaveBars();
        Reload();
    }

    private void OpenAppearance()
    {
        if (Current is not { } bar) return;
        var originalItems = bar.Items.ToArray();
        MasterForm.FormMaster?.EditShortcutBarAppearance(bar, draft =>
        {
            var saved = JsonConfigService.Settings.ShortcutBars.Find(savedBar => savedBar.Id == bar.Id);
            if (saved == null) return;
            saved.Appearance = draft.Appearance;
            saved.Monitor = draft.Monitor;
            saved.Edge = draft.Edge;
            saved.Alignment = draft.Alignment;
            saved.IconSize = draft.IconSize;
            saved.Margin = draft.Margin;
            saved.MagnifyIcons = draft.MagnifyIcons;
            saved.IconMagnificationPercent = draft.IconMagnificationPercent;
            saved.MagnifyOutsideBar = draft.MagnifyOutsideBar;
            for (int i = 0; i < originalItems.Length; i++)
                if (saved.Items.Contains(originalItems[i])) originalItems[i].IconPng = draft.Items[i].IconPng;
            SaveBars();
        });
    }

    private void NewShortcut()
    {
        _binding = true;
        _items.SelectedIndex = -1;
        _binding = false;
        BindShortcut();
        _itemName.Focus();
    }

    private void RefreshItems(int select = 0)
    {
        _binding = true;
        _items.Items.Clear();
        if (Current is { } bar)
            _items.Items.AddRange(bar.Items.Cast<object>().ToArray());
        _items.SelectedIndex = _items.Items.Count == 0 || select < 0 ? -1 : Math.Min(select, _items.Items.Count - 1);
        _binding = false;
        BindShortcut();
    }

    private void BindShortcut()
    {
        var item = SelectedItem;
        _isNewShortcut = item == null;
        _itemName.Text = item?.Name ?? "";
        _target.Text = item?.Target ?? "";
        _save.Text = _isNewShortcut ? "Adicionar atalho" : "Salvar atalho";
        _removeItem.Enabled = item != null;
        _previous.Enabled = item != null && _items.SelectedIndex > 0;
        _next.Enabled = item != null && _items.SelectedIndex < _items.Items.Count - 1;
        SetStatus("Executável, atalho do Windows, pasta ou endereço HTTP(S).");
    }

    private void BrowseTarget()
    {
        using var picker = new OpenFileDialog { Filter = "Programas e atalhos|*.exe;*.lnk;*.url;*.appref-ms", CheckFileExists = true, DereferenceLinks = false };
        if (picker.ShowDialog(this) == DialogResult.OK) SetTarget(picker.FileName);
    }

    private void BrowseFolder()
    {
        using var picker = new FolderBrowserDialog { ShowNewFolderButton = false };
        if (picker.ShowDialog(this) == DialogResult.OK) SetTarget(picker.SelectedPath);
    }

    private void SetTarget(string path)
    {
        _target.Text = path;
        if (string.IsNullOrWhiteSpace(_itemName.Text))
            _itemName.Text = Path.GetFileNameWithoutExtension(Path.TrimEndingDirectorySeparator(path));
    }

    private void SaveShortcut()
    {
        if (Current is not { } bar) return;
        string target = _target.Text.Trim().Trim('"');
        if (!ShortcutTargets.IsValid(target))
        {
            SetStatus("Informe um endereço HTTP(S), um executável, uma pasta ou um atalho existente.");
            _target.Focus();
            return;
        }
        string name = _itemName.Text.Trim();
        if (name.Length == 0)
            name = ShortcutTargets.IsWebAddress(target) ? new Uri(target).Host : Path.GetFileNameWithoutExtension(Path.TrimEndingDirectorySeparator(target));
        if (string.IsNullOrWhiteSpace(name)) name = target;

        int index = _items.SelectedIndex;
        if (_isNewShortcut || index < 0)
        {
            index = bar.Items.Count;
            bar.Items.Add(new ShortcutBarItem { Name = name, Target = target });
        }
        else
        {
            var item = bar.Items[index];
            item.Name = name;
            item.Target = target;
        }
        SaveBars();
        RefreshItems(index);
        SetStatus("Atalho salvo.");
    }

    private void RemoveShortcut()
    {
        if (Current is not { } bar || _items.SelectedIndex < 0) return;
        int index = _items.SelectedIndex;
        bar.Items.RemoveAt(index);
        SaveBars();
        RefreshItems(index);
    }

    private void MoveItem(int change)
    {
        if (Current is not { } bar || _items.SelectedIndex < 0) return;
        int index = _items.SelectedIndex;
        int destination = index + change;
        if (destination < 0 || destination >= bar.Items.Count) return;
        (bar.Items[index], bar.Items[destination]) = (bar.Items[destination], bar.Items[index]);
        SaveBars();
        RefreshItems(destination);
    }

    private void SetStatus(string message) => _status.Text = message;

    private void SaveBars()
    {
        JsonConfigService.SaveSettings();
        ProfileManagerService.SaveCurrentToActiveProfile();
        SyncWindows();
    }

    private void SyncWindows()
    {
        var bars = JsonConfigService.Settings.ShortcutBars.Where(bar => bar.IsEnabled).ToList();
        foreach (string id in _windows.Keys.Where(id => !bars.Any(bar => bar.Id == id)).ToArray())
        {
            _windows[id].Dispose();
            _windows.Remove(id);
        }
        foreach (var bar in bars)
        {
            if (!_windows.TryGetValue(bar.Id, out var window) || window.IsDisposed)
                _windows[bar.Id] = window = new ShortcutBarForm(bar);
            window.RefreshBar(bar);
            if (!window.Visible)
            {
                var placement = window.Bounds;
                window.Show();
                // Windows can impose its minimum top-level width on the initial show.
                if (window.Bounds != placement)
                    window.ApplyConfig(bar.Appearance, placement);
            }
        }
        _monitorTimer.Enabled = _windows.Count > 0;
    }

    internal void ApplyTheme()
    {
        BackColor = PanelTheme.Form;
        PanelTheme.Apply(this);
        PanelTheme.StyleButton(_barsTab, _page == 0);
        PanelTheme.StyleButton(_cardsTab, _page == 1);
        PanelTheme.StyleButton(_taskbarsTab, _page == 2);
        _taskbars.ApplyTheme();
        foreach (var window in _windows.Values) window.Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _monitorTimer.Dispose();
            foreach (var window in _windows.Values) window.Dispose();
            _windows.Clear();
        }
        base.Dispose(disposing);
    }
}
