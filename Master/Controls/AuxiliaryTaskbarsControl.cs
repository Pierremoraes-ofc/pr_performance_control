using Master.Forms;
using Master.Models;
using Master.Services;

namespace Master.Controls;

internal sealed class AuxiliaryTaskbarsControl : UserControl
{
    private readonly ComboBox _presets = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 226 };
    private readonly ListBox _bars = new() { Dock = DockStyle.Fill, IntegralHeight = false };
    private readonly Button _edit, _toggle, _remove;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 1000 };
    private readonly Dictionary<string, AuxiliaryTaskbarForm> _windows = [];

    internal AuxiliaryTaskbarsControl()
    {
        var presets = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 43, Padding = new Padding(6), WrapContents = false };
        _presets.Items.AddRange(["Barra auxiliar completa", "Monitor de desempenho", "Barra de jogos", "Barra em branco"]);
        _presets.SelectedIndex = 0;
        var create = Button("Criar barra", Create);
        create.Tag = "theme-primary";
        presets.Controls.AddRange([_presets, create]);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 43, Padding = new Padding(6), WrapContents = false };
        _edit = Button("Configurar", () => WithSelected(Edit));
        _toggle = Button("Ocultar", () => WithSelected(Toggle));
        _remove = Button("Excluir", () => WithSelected(Remove));
        actions.Controls.AddRange([_edit, _toggle, _remove]);
        Controls.AddRange([_bars, actions, presets]);
        _bars.SelectedIndexChanged += (_, _) => UpdateButtons();
        _bars.DoubleClick += (_, _) => WithSelected(Edit);
        _timer.Tick += (_, _) =>
        {
            if (JsonConfigService.Settings.AuxiliaryTaskbars.Any(bar => bar.IsEnabled &&
                    bar.Items.Any(item => item.Kind == AuxiliaryTaskbarItemKind.Recent)))
                AuxiliaryTaskbarApps.ObserveForeground();
            foreach (var window in _windows.Values)
            {
                window.RefreshPlacement();
                window.RefreshValues();
            }
        };
        UpdateButtons();
    }

    internal void Reload(string? selected = null)
    {
        selected ??= (_bars.SelectedItem as AuxiliaryTaskbarConfig)?.Id;
        var bars = JsonConfigService.Settings.AuxiliaryTaskbars;
        _bars.Items.Clear();
        _bars.Items.AddRange(bars.Cast<object>().ToArray());
        int index = bars.FindIndex(bar => bar.Id == selected);
        if (bars.Count > 0) _bars.SelectedIndex = Math.Max(0, index);
        UpdateButtons();
        Synchronize();
    }

    private void Synchronize()
    {
        var enabled = JsonConfigService.Settings.AuxiliaryTaskbars.Where(bar => bar.IsEnabled).ToArray();
        foreach (string id in _windows.Keys.Where(id => !enabled.Any(bar => bar.Id == id)).ToArray())
        {
            _windows[id].Dispose();
            _windows.Remove(id);
        }
        foreach (var bar in enabled)
        {
            string id = bar.Id;
            if (_windows.TryGetValue(id, out var existing))
            {
                existing.RefreshConfig(bar);
                continue;
            }
            var window = new AuxiliaryTaskbarForm(bar, () => WithBar(id, Edit), () => WithBar(id, Toggle));
            _windows[id] = window;
            window.Show();
            window.RefreshPlacement();
        }
        _timer.Enabled = _windows.Count > 0;
    }

    private void Create()
    {
        var bar = AuxiliaryTaskbarCatalog.CreatePreset(_presets.SelectedIndex);
        var bars = JsonConfigService.Settings.AuxiliaryTaskbars;
        string name = bar.Name;
        int suffix = 2;
        while (bars.Any(existing => existing.Name.Equals(bar.Name, StringComparison.CurrentCultureIgnoreCase)))
            bar.Name = $"{name} {suffix++}";
        bars.Add(bar);
        Save(bar.Id);
    }

    private void Edit(AuxiliaryTaskbarConfig bar)
    {
        var bars = JsonConfigService.Settings.AuxiliaryTaskbars;
        MasterForm.FormMaster?.EditAuxiliaryTaskbar(bar, draft =>
        {
            if (!ReferenceEquals(bars, JsonConfigService.Settings.AuxiliaryTaskbars)) return;
            int index = bars.FindIndex(item => item.Id == bar.Id);
            if (index < 0) return;
            draft.IsEnabled = bars[index].IsEnabled;
            bars[index] = draft;
            Save(bar.Id);
        });
    }

    private void Toggle(AuxiliaryTaskbarConfig bar) { bar.IsEnabled = !bar.IsEnabled; Save(bar.Id); }

    private void Remove(AuxiliaryTaskbarConfig bar)
    {
        if (MessageBox.Show(this, $"Excluir a barra '{bar.Name}'?", "Barra auxiliar", MessageBoxButtons.YesNo,
            MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        MasterForm.FormMaster?.CloseAuxiliaryTaskbarEditor(bar.Id);
        JsonConfigService.Settings.AuxiliaryTaskbars.Remove(bar);
        Save();
    }

    private void Save(string? id = null)
    {
        JsonConfigService.SaveSettings();
        ProfileManagerService.SaveCurrentToActiveProfile();
        Reload(id);
    }

    private void WithBar(string id, Action<AuxiliaryTaskbarConfig> action)
    {
        if (JsonConfigService.Settings.AuxiliaryTaskbars.Find(bar => bar.Id == id) is { } bar) action(bar);
    }

    private void WithSelected(Action<AuxiliaryTaskbarConfig> action)
    {
        if (_bars.SelectedItem is AuxiliaryTaskbarConfig bar) action(bar);
    }

    private void UpdateButtons()
    {
        var bar = _bars.SelectedItem as AuxiliaryTaskbarConfig;
        _edit.Enabled = _toggle.Enabled = _remove.Enabled = bar != null;
        _toggle.Text = bar?.IsEnabled == true ? "Ocultar" : "Exibir";
    }

    internal void ApplyTheme()
    {
        PanelTheme.Apply(this);
        _bars.BackColor = PanelTheme.Input;
        _bars.ForeColor = PanelTheme.On(PanelTheme.Input);
    }

    private static Button Button(string label, Action run)
    {
        var button = new Button { Text = label, Size = new Size(101, 28), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
        button.Click += (_, _) => run();
        return button;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
            foreach (var window in _windows.Values) window.Dispose();
            _windows.Clear();
        }
        base.Dispose(disposing);
    }
}
