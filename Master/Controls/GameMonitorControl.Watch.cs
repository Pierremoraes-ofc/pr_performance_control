using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using Master.Services;

namespace Master.Controls;

internal sealed partial class GameMonitorControl
{
    private PresentMonGameCapture? _armed;
    private string? _armedPath;
    private long _armedSince, _nextWatchCheck;
    private string? _preparedReportPath;

    private void ConfigureWatch()
    {
        if (_armed != null)
        {
            DisarmWatch(clearSetting: true);
            ShowIdle();
            UpdateButtons();
            return;
        }
        using var picker = new OpenFileDialog
        {
            Filter = "Executável do jogo (*.exe)|*.exe", CheckFileExists = true, Title = "Executável para monitorar ao abrir"
        };
        if (picker.ShowDialog(this) != DialogResult.OK) return;
        HudSettings.WatchExecutable = picker.FileName;
        JsonConfigService.SaveSettings();
        ArmConfiguredWatch();
    }

    private void ArmConfiguredWatch()
    {
        if (_session != null || _armed != null || HudSettings.WatchExecutable is not { Length: > 0 } path) return;
        if (!File.Exists(path))
        {
            ShowIdle("O executável configurado para monitoramento automático não foi encontrado.");
            return;
        }
        try
        {
            _armedSince = Stopwatch.GetTimestamp();
            _armed = new PresentMonGameCapture(0, Path.GetFileName(path), FiveMGameProcess.IsLauncher(path));
            _armedPath = path;
            _nextWatchCheck = 0;
            _status.Text = $"Esperando {Path.GetFileName(path)} abrir…";
            _timer.Start();
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            ShowIdle($"Não foi possível preparar a captura. {ex.Message}");
        }
        UpdateButtons();
    }

    private void PollWatch()
    {
        if (_armed is not { } capture || _armedPath is not { } path) return;
        if (capture.HasExited)
        {
            string error = capture.ReadFailure() ?? "O PresentMon encerrou a espera.";
            DisarmWatch(clearSetting: false);
            ShowIdle(error);
            UpdateButtons();
            return;
        }
        long now = Environment.TickCount64;
        if (now < _nextWatchCheck) return;
        _nextWatchCheck = now + 300;
        if (FiveMGameProcess.IsLauncher(path))
        {
            if (FiveMGameProcess.FindRenderer() is { } renderer) StartWatchedTarget(capture, renderer);
            return;
        }
        var matches = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(path));
        try
        {
            foreach (var process in matches)
            {
                GameTarget target;
                try
                {
                    if (!string.Equals(process.MainModule?.FileName, path, StringComparison.OrdinalIgnoreCase)) continue;
                    string name = process.ProcessName;
                    string title = process.MainWindowTitle;
                    target = new GameTarget(process.Id, name, string.IsNullOrWhiteSpace(title) ? name : title,
                        process.StartTime.ToUniversalTime());
                }
                catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or UnauthorizedAccessException) { continue; }

                StartWatchedTarget(capture, target);
                return;
            }
        }
        finally { foreach (var process in matches) process.Dispose(); }
    }

    private void StartWatchedTarget(PresentMonGameCapture capture, GameTarget target)
    {
        _armed = null;
        _armedPath = null;
        var prepared = _preparedReportPath;
        _preparedReportPath = null;
        if (StartMonitoring(target, capture) is not null)
        {
            capture.Dispose();
            _timer.Stop();
        }
        else if (prepared != null && _session is { } session)
        {
            try { session.StartReport(prepared, HudSettings.Analysis, includeStartup: true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                capture.CaptureStartupFields = false;
                ShowSaveError(ex.Message);
            }
        }
        UpdateButtons();
    }

    private void DisarmWatch(bool clearSetting)
    {
        if (_armed != null)
        {
            _armed.Dispose();
            _armed = null;
            _armedPath = null;
            _preparedReportPath = null;
            if (_session == null) _timer.Stop();
        }
        if (clearSetting)
        {
            HudSettings.WatchExecutable = null;
            JsonConfigService.SaveSettings();
        }
    }

    private void PrepareRecording()
    {
        if (_armed is not { } capture || _armedPath is not { } path) return;
        if (_preparedReportPath != null)
        {
            _preparedReportPath = null;
            capture.CaptureStartupFields = false;
            UpdateButtons();
            return;
        }
        using var picker = ReportFilePicker(Path.GetFileNameWithoutExtension(path));
        if (picker.ShowDialog(this) != DialogResult.OK) return;
        if (_armed == capture)
        {
            _preparedReportPath = picker.FileName;
            capture.CaptureStartupFields = true;
        }
        else if (_session is { Recording: false } session &&
                 (session.Target.ProcessName.Equals(Path.GetFileNameWithoutExtension(path), StringComparison.OrdinalIgnoreCase) ||
                  FiveMGameProcess.IsLauncher(path) && FiveMGameProcess.IsRenderer(session.Target.ProcessName)))
        {
            try { session.StartReport(picker.FileName, HudSettings.Analysis, includeStartup: true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { ShowSaveError(ex.Message); }
        }
        UpdateButtons();
    }
}
