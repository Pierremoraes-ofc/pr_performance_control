using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using Master.Forms;
using Master.Services;

namespace Master.Controls;

internal sealed partial class GameMonitorControl : UserControl
{
    internal const string PageTitle = "Monitor de Jogo";
    private readonly ComboBox _targets = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "Processo do jogo" };
    private readonly Button _refresh = new() { Dock = DockStyle.Fill, Text = "Atualizar lista" };
    private readonly Button _monitor = new() { Dock = DockStyle.Fill, Text = "Ativar monitoramento", Tag = "theme-primary" };
    private readonly Button _record = new() { Dock = DockStyle.Fill, Enabled = false };
    private readonly CheckBox _showOverlay = new() { Dock = DockStyle.Fill, Checked = true, Text = "Exibir HUD sobre o jogo" };
    private readonly Label _status = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.TopLeft };
    private readonly Button _openReport = new() { Dock = DockStyle.Fill, Text = "Abrir último relatório", Visible = false };
    private readonly Button _watch = new() { Dock = DockStyle.Fill, Text = "Monitorar ao abrir…" };
    private readonly Button _analyze = new() { Dock = DockStyle.Fill, Text = "Diagnóstico" };
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 200 };
    private GameCaptureSession? _session;
    private GameCaptureSession? _lastCompletedSession;
    private GameMonitorOverlay? _overlay;
    private bool _saving;
    private string? _reportPath;
    internal GameTarget? MonitoredGame => _session?.Target;

    public GameMonitorControl()
    {
        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 7, Padding = new Padding(10, 5, 10, 7) };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        foreach (int height in new[] { 29, 32, 35, 33, 40, 32 })
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        grid.Controls.Add(new Label { Text = "Selecione a janela do jogo", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        grid.Controls.Add(_watch, 1, 0);
        grid.Controls.Add(_targets, 0, 1);
        grid.Controls.Add(_refresh, 1, 1);
        grid.Controls.Add(_monitor, 0, 2);
        grid.Controls.Add(_record, 1, 2);
        grid.Controls.Add(_showOverlay, 0, 3);
        grid.Controls.Add(_switchMetrics, 1, 3);
        UseFullRow(_status, 4);
        grid.Controls.Add(_analyze, 0, 5);
        grid.Controls.Add(_openReport, 1, 5);
        UseFullRow(BuildDashboard(), 6);
        Controls.Add(grid);

        _refresh.Click += (_, _) => RefreshTargets();
        _targets.SelectedIndexChanged += (_, _) => UpdateButtons();
        _monitor.Click += (_, _) => ToggleMonitoring();
        _record.Click += async (_, _) => await ToggleRecordingAsync();
        _openReport.Click += (_, _) => OpenReport();
        _watch.Click += (_, _) => ConfigureWatch();
        _analyze.Click += (_, _) => ShowDiagnosis();
        _timer.Tick += (_, _) => UpdateMonitor();
        ApplySettings();
        ApplyTheme();
        if (_armed == null) ShowIdle();

        void UseFullRow(Control control, int row)
        {
            grid.Controls.Add(control, 0, row);
            grid.SetColumnSpan(control, 2);
        }
    }

    public void ApplyTheme()
    {
        BackColor = PanelTheme.Form;
        PanelTheme.Apply(this);
    }

    public void OnNavigatedTo()
    {
        if (_session == null) RefreshTargets();
    }

    private void RefreshTargets()
    {
        var previous = _targets.SelectedItem as GameTarget;
        var available = GameTarget.ListWindows();
        _targets.BeginUpdate();
        _targets.Items.Clear();
        _targets.Items.AddRange(available);
        _targets.SelectedItem = available.FirstOrDefault(target => target.ProcessId == previous?.ProcessId && target.StartTimeUtc == previous.StartTimeUtc);
        _targets.EndUpdate();
        UpdateButtons();
    }

    private void ToggleMonitoring()
    {
        if (_session != null)
        {
            if (HudSettings.WatchExecutable != null) DisarmWatch(clearSetting: true);
            StopMonitoring("monitoringStopped");
            return;
        }
        if (_targets.SelectedItem is GameTarget target) StartMonitoring(target);
    }

    internal string? StartMonitoring(GameTarget target) => StartMonitoring(target, null);

    private string? StartMonitoring(GameTarget target, PresentMonGameCapture? prearmed)
    {
        if (_session != null) return "Já existe um jogo em monitoramento.";
        string? error = null;
        try
        {
            if (FiveMGameProcess.IsLauncher(target.ProcessName))
                target = FiveMGameProcess.FindRenderer() ?? throw new InvalidOperationException(
                    "O FiveM ainda não iniciou o processo do jogo. Aguarde a abertura ou use Monitorar ao abrir.");
            if (!_targets.Items.Contains(target)) _targets.Items.Add(target);
            _targets.SelectedItem = target;
            if (prearmed == null) DisarmWatch(clearSetting: false);
            _session = new GameCaptureSession(target, prearmed, _armedSince);
            _session.ReadWireView = HudSettings.ReadWireView;
            ResetPresentation();
            RefreshShortcut();
            _timer.Start();
            UpdateMonitor();
        }
        catch (Exception ex) when (ex is Win32Exception or ArgumentException or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            error = $"Falha ao iniciar o monitoramento. {ex.Message}";
            ShowIdle(error);
        }
        UpdateButtons();
        return error;
    }

    internal void StopMonitoring() => StopMonitoring("monitoringStopped");

    private async Task ToggleRecordingAsync()
    {
        if (_session is not { } session) { PrepareRecording(); return; }
        if (session.Recording)
        {
            _saving = true;
            UpdateButtons();
            try { SetReport(await session.StopReportAsync("recordingStopped")); }
            catch (IOException ex) { ShowSaveError(ex.Message); }
            finally { _saving = false; UpdateButtons(); }
            return;
        }

        using var dialog = ReportFilePicker(session.Target.ProcessName);
        if (dialog.ShowDialog(this) != DialogResult.OK || _session != session) return;
        try { session.StartReport(dialog.FileName, HudSettings.Analysis ?? new()); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { ShowSaveError(ex.Message); }
        UpdateButtons();
    }

    private static SaveFileDialog ReportFilePicker(string processName) => new()
    {
        Title = "Gravar relatório de diagnóstico", Filter = "Relatório JSON (*.json)|*.json",
        DefaultExt = "json", AddExtension = true, OverwritePrompt = true,
        FileName = $"{processName}-{DateTime.Now:yyyyMMdd-HHmmss}.json"
    };

    private void UpdateMonitor()
    {
        if (_session is not { } session) { PollWatch(); return; }
        if (session.SourceExited || session.TargetExited)
        {
            bool targetExited = session.TargetExited;
            string? error = session.SourceError;
            string message = targetExited ? "O processo do jogo encerrou." : "O PresentMon encerrou a captura.";
            if (!targetExited && !string.IsNullOrEmpty(error)) message += " " + error;
            if (!targetExited && !Visible) Master.biblioteca.Notification("error", PageTitle, message);
            StopMonitoring(targetExited ? "targetExited" : "frameSourceExited", message);
            if (targetExited && HudSettings.WatchExecutable != null) ArmConfiguredWatch();
            return;
        }
        if (session.ReportFailure != null && !_saving)
        {
            _ = ToggleRecordingAsync();
            return;
        }

        session.RefreshWindow();
        var snapshot = session.Snapshot;
        string window = snapshot?.Window.State switch
        {
            "foreground" => "Jogo em primeiro plano",
            "background" => "Jogo em segundo plano",
            "minimized" => "Jogo minimizado",
            "windowUnavailable" => "Janela do jogo indisponível",
            _ => "Detectando a janela"
        };
        string recording = _saving ? "Salvando relatório…" : session.Recording ? "Gravando relatório JSON" : "Gravação desativada";
        string frameStatus = snapshot?.Frames.ApplicationFps is not null ? "Capturando quadros" :
            snapshot?.FrameQpc > 0 ? "Aguardando novos quadros" : "Aguardando os primeiros quadros";
        _status.Text = $"{window} · {frameStatus}\r\n{recording}";
        UpdatePresentation(session);
    }

    private void StopMonitoring(string reason, string? status = null)
    {
        if (_session is not { } session) return;
        _timer.Stop();
        _overlay?.HideOverlay();
        _session = null;
        SyncShortcutContext(false);
        try
        {
            string? report = session.Shutdown(reason);
            if (report != null) SetReport(report);
        }
        catch (IOException ex) { ShowSaveError(ex.Message); }
        ShowFinalStatistics(session);
        _lastCompletedSession = session;
        ShowIdle(status);
        UpdateButtons();
    }

    private void ShowIdle(string? status = null)
    {
        _status.Text = status ?? "Ative o monitoramento para ler FPS. Você pode iniciar a gravação do relatório a qualquer momento durante a captura.";
    }

    private void UpdateButtons()
    {
        _targets.Enabled = _refresh.Enabled = _session == null;
        _watch.Enabled = _session == null;
        _watch.Text = _armed != null ? "Parar espera" : "Monitorar ao abrir…";
        _monitor.Enabled = _session != null || _targets.SelectedItem != null;
        _monitor.Text = _session != null ? "Desativar monitoramento" : "Ativar monitoramento";
        _record.Enabled = (_session != null || _armed != null) && !_saving;
        _record.Text = _saving ? "Salvando…" : _session?.Recording == true ? "Parar e salvar" :
            _preparedReportPath != null ? "Cancelar gravação inicial" : _armed != null ? "Gravar desde a abertura" : "Gravar relatório";
    }

    private void SetReport(string path)
    {
        _reportPath = path;
        _openReport.Visible = true;
    }

    private void OpenReport()
    {
        if (_reportPath == null) return;
        try { using var process = Process.Start(new ProcessStartInfo(_reportPath) { UseShellExecute = true }); }
        catch (Win32Exception ex) { ShowSaveError(ex.Message); }
    }

    private void ShowSaveError(string message) => MessageBox.Show(this, message, PageTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public void Shutdown()
    {
        DisarmWatch(clearSetting: false);
        StopMonitoring("applicationClosing");
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Shutdown();
            _timer.Dispose();
            ReleaseShortcut();
            _overlay?.Dispose();
        }
        base.Dispose(disposing);
    }
}
