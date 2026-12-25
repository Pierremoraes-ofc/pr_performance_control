using System.Runtime.InteropServices;
using Master.Forms;
using Master.Models;
using Master.Services;

namespace Master.Controls;

internal sealed partial class GameMonitorControl
{
    private const int EditHotkeyId = 9130, HotkeyMessage = 0x0312;
    private readonly Button _editShortcut = new() { Dock = DockStyle.Fill };
    private readonly Button _switchMetrics = new() { Dock = DockStyle.Fill, Text = "Configurar HUD" };
    private readonly CheckBox _readWireView = new() { Text = "Ler WireView Pro II por USB", Dock = DockStyle.Fill };
    private readonly ThemedScrollPanel _live = new();
    private readonly ThemedScrollPanel _options = new() { Visible = false };
    private readonly GameHudGrid _dashboard = new() { Dock = DockStyle.Fill };
    private readonly Dictionary<string, CheckBox> _visibility = new();
    private readonly Queue<double?> _fpsHistory = new(), _frameHistory = new();
    private GameCaptureSnapshot? _lastSnapshot;
    private GameHudValues? _values;
    private GameHudMetric[] _visibleMetrics = [];
    private long _lastGraphFrame, _lastGraphTick;
    private bool _loadingSettings, _shortcutRegistered, _shortcutFailed, _shortcutContext, _choosingShortcut;

    private static GameHudSettings HudSettings => JsonConfigService.Settings.GameHud ??= new();

    private Control BuildDashboard()
    {
        var body = new Panel { Dock = DockStyle.Fill };
        _live.Content.Controls.Add(_dashboard);
        _live.SizeChanged += (_, _) => SizeDashboard();
        body.Controls.Add(_live);
        body.Controls.Add(_options);
        _switchMetrics.Click += (_, _) =>
        {
            bool editing = !_options.Visible;
            _options.Visible = editing;
            _live.Visible = !editing;
            if (editing) _options.BringToFront();
            _switchMetrics.Text = editing ? "Voltar às leituras" : "Configurar HUD";
        };

        var layout = new TableLayoutPanel { ColumnCount = 2, Dock = DockStyle.Fill, Padding = new Padding(6) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        Row(_editShortcut, null, 33);
        Row(BuildAppearanceEditor(), null, 237);
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        var onlyFps = new Button { Dock = DockStyle.Fill, Text = "Somente FPS" };
        var all = new Button { Dock = DockStyle.Fill, Text = "Todas as métricas" };
        Row(onlyFps, all, 35);
        onlyFps.Click += (_, _) => SelectMetrics(metric => metric.Id == "fps");
        all.Click += (_, _) => SelectMetrics(_ => true);
        Row(_readWireView, null, 27);
        _readWireView.CheckedChanged += (_, _) =>
        {
            if (_loadingSettings) return;
            HudSettings.ReadWireView = _readWireView.Checked;
            if (_session != null) _session.ReadWireView = _readWireView.Checked;
            SaveVisibility();
        };

        foreach (var section in GameHudMetrics.Catalog.GroupBy(metric => metric.Section))
        {
            Row(new Label { Text = section.Key, Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft }, null, 25);
            var boxes = new List<CheckBox>();
            foreach (var metric in section)
            {
                var box = new CheckBox { Dock = DockStyle.Fill, Text = metric.Label, AutoEllipsis = true };
                box.CheckedChanged += (_, _) => { if (!_loadingSettings) SaveVisibility(); };
                _visibility.Add(metric.Id, box);
                boxes.Add(box);
            }
            for (int i = 0; i < boxes.Count; i += 2) Row(boxes[i], boxes.ElementAtOrDefault(i + 1), 23, span: false);
        }
        _options.Content.Controls.Add(layout);
        _options.SizeChanged += (_, _) => SizeScroll(_options, (int)layout.RowStyles.Cast<RowStyle>().Sum(row => row.Height) + 12);
        _showOverlay.CheckedChanged += (_, _) =>
        {
            if (_loadingSettings) return;
            HudSettings.ShowOverlay = _showOverlay.Checked;
            JsonConfigService.SaveSettings();
            RefreshShortcut();
            UpdatePresentation(_session);
        };
        _editShortcut.Click += (_, _) => ChooseShortcut();
        return body;

        void Row(Control first, Control? second, int height, bool span = true)
        {
            int row = layout.RowCount++;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
            layout.Controls.Add(first, 0, row);
            if (second != null) layout.Controls.Add(second, 1, row);
            else if (span) layout.SetColumnSpan(first, 2);
        }
    }

    internal void ApplySettings()
    {
        _overlay?.HideOverlay();
        _overlay?.Dispose();
        _overlay = null;
        _loadingSettings = true;
        var settings = HudSettings;
        settings.Appearance ??= new();
        settings.Analysis ??= new();
        var hidden = new HashSet<string>(settings.HiddenMetrics ?? []);
        _showOverlay.Checked = settings.ShowOverlay;
        _readWireView.Checked = settings.ReadWireView;
        foreach (var (id, box) in _visibility) box.Checked = !hidden.Contains(id);
        _loadingSettings = false;
        if (_session != null) _session.ReadWireView = settings.ReadWireView;
        if (settings.EditShortcut == Keys.None) settings.EditShortcut = Keys.Insert;
        RefreshVisibleMetrics();
        RefreshShortcut();
        LoadAppearanceEditor();
        if (_session == null && !string.Equals(_armedPath, settings.WatchExecutable, StringComparison.OrdinalIgnoreCase))
        {
            DisarmWatch(clearSetting: false);
            ArmConfiguredWatch();
        }
    }

    private void SelectMetrics(Func<GameHudMetric, bool> predicate)
    {
        _loadingSettings = true;
        foreach (var metric in GameHudMetrics.Catalog) _visibility[metric.Id].Checked = predicate(metric);
        _loadingSettings = false;
        SaveVisibility();
    }

    private void SaveVisibility()
    {
        HudSettings.HiddenMetrics = _visibility.Where(pair => !pair.Value.Checked).Select(pair => pair.Key).ToArray();
        JsonConfigService.SaveSettings();
        RefreshVisibleMetrics();
    }

    private void RefreshVisibleMetrics()
    {
        _visibleMetrics = GameHudMetrics.Catalog.Where(metric => _visibility[metric.Id].Checked &&
            (metric.Section != GameHudMetrics.Accessory || HudSettings.ReadWireView)).ToArray();
        _dashboard.UpdateContent(_values, _visibleMetrics);
        SizeDashboard();
        UpdatePresentation(_session);
    }

    private void SizeDashboard()
    {
        int width = Math.Max(1, _live.Width - 10);
        SizeScroll(_live, GameHudGrid.NaturalHeight(_visibleMetrics, width));
    }

    private static void SizeScroll(ThemedScrollPanel scroll, int height)
    {
        scroll.Content.Size = new Size(Math.Max(1, scroll.Width - 10), height);
        scroll.RefreshScroll();
    }

    private void ResetPresentation()
    {
        _fpsHistory.Clear();
        _frameHistory.Clear();
        _lastSnapshot = null;
        _lastGraphFrame = _lastGraphTick = 0;
        _values = null;
        _dashboard.UpdateContent(null, _visibleMetrics);
    }

    private void UpdatePresentation(GameCaptureSession? session)
    {
        if (session?.Snapshot is { } sample && !ReferenceEquals(sample, _lastSnapshot))
        {
            _lastSnapshot = sample;
            long now = Environment.TickCount64;
            if (now - _lastGraphTick >= 1000 && (sample.FrameQpc != _lastGraphFrame || sample.Frames.FrameRecords == 0))
            {
                AddPoint(_fpsHistory, sample.Frames.ApplicationFps);
                AddPoint(_frameHistory, sample.Frames.MeanPresentIntervalMs);
                _lastGraphFrame = sample.FrameQpc;
                _lastGraphTick = now;
            }
            UpdateValues(sample, sample.SessionFps, session);
        }

        if (session == null || !_showOverlay.Checked)
        {
            _overlay?.HideOverlay();
            SyncShortcutContext(false);
            return;
        }
        var bounds = session.ForegroundBounds;
        if (bounds.HasValue && _overlay == null)
        {
            _overlay = new GameMonitorOverlay(HudSettings);
            _overlay.LayoutSaved += JsonConfigService.SaveSettings;
            _overlay.EditingChanged += active => _session?.MarkHudEditing(active);
        }
        _overlay?.Render(bounds, _values, _visibleMetrics);
        SyncShortcutContext(_overlay?.Visible == true && (bounds.HasValue || _overlay.Editing));
    }

    private static void AddPoint(Queue<double?> history, double? value)
    {
        if (history.Count >= 60) history.Dequeue();
        history.Enqueue(value);
    }

    private void UpdateValues(GameCaptureSnapshot? sample, GameSessionFps? stats, GameCaptureSession session)
    {
        _values = new GameHudValues(sample, stats, session.Adapters, _fpsHistory.ToArray(), _frameHistory.ToArray());
        _dashboard.UpdateContent(_values, _visibleMetrics);
        if (_options.Visible) UpdateStylePreview();
    }

    private void ShowFinalStatistics(GameCaptureSession session) => UpdateValues(session.Snapshot, session.SessionFps, session);

    private void ChooseShortcut()
    {
        _choosingShortcut = true;
        ReleaseShortcut();
        using var picker = new Form
        {
            Text = "Atalho para ajustar o HUD", KeyPreview = true, StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(300, 75), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false,
            MinimizeBox = false, ShowInTaskbar = false
        };
        picker.Controls.Add(new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
            Text = "Pressione o atalho desejado.\r\nEsc cancela." });
        Keys selected = Keys.None;
        picker.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape) { picker.DialogResult = DialogResult.Cancel; return; }
            if (e.KeyCode is Keys.None or Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin or Keys.F12) return;
            selected = e.KeyData;
            e.SuppressKeyPress = true;
            picker.DialogResult = DialogResult.OK;
        };
        PanelTheme.Apply(picker);
        DialogResult result;
        try { result = picker.ShowDialog(this); }
        finally { _choosingShortcut = false; }
        if (result == DialogResult.OK)
        {
            Keys previous = HudSettings.EditShortcut;
            HudSettings.EditShortcut = selected;
            RefreshShortcut(probe: true);
            if (_shortcutFailed)
            {
                HudSettings.EditShortcut = previous;
                RefreshShortcut();
                MessageBox.Show(this, "Esse atalho já está em uso ou foi reservado pelo Windows.", PageTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            JsonConfigService.SaveSettings();
        }
        RefreshShortcut();
    }

    private void SyncShortcutContext(bool enabled)
    {
        if (_shortcutContext == enabled) return;
        _shortcutContext = enabled;
        RefreshShortcut();
    }

    private void RefreshShortcut(bool probe = false)
    {
        ReleaseShortcut();
        Keys key = HudSettings.EditShortcut;
        _shortcutFailed = false;
        if (!_choosingShortcut && (probe || _shortcutContext) && _showOverlay.Checked)
        {
            uint flags = 0x4000;
            if ((key & Keys.Alt) != 0) flags |= 1;
            if ((key & Keys.Control) != 0) flags |= 2;
            if ((key & Keys.Shift) != 0) flags |= 4;
            _shortcutRegistered = RegisterHotKey(Handle, EditHotkeyId, flags, (uint)(key & Keys.KeyCode));
            _shortcutFailed = !_shortcutRegistered;
        }
        string text = new KeysConverter().ConvertToString(key) ?? key.ToString();
        _editShortcut.Text = _shortcutFailed ? $"Atalho indisponível ({text})" : $"Atalho do HUD ({text})";
    }

    private void ReleaseShortcut()
    {
        if (!_shortcutRegistered) return;
        if (IsHandleCreated) UnregisterHotKey(Handle, EditHotkeyId);
        _shortcutRegistered = false;
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == HotkeyMessage && message.WParam.ToInt64() == EditHotkeyId && _session is { } session && _overlay is { } overlay)
        {
            if (overlay.Editing || session.ForegroundBounds.HasValue) overlay.ToggleEdit(session.GameWindowHandle);
            return;
        }
        base.WndProc(ref message);
    }

    [DllImport("user32.dll", SetLastError = true)] private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool UnregisterHotKey(IntPtr window, int id);
}
