using System.Diagnostics;
using System.Runtime.InteropServices;
using Master.Services;
using NAudio.CoreAudioApi;

namespace Master.Controls;

public partial class ScreenRecorderControl
{
    private bool _startingRecording;
    private sealed record AudioEndpointItem(string Id, string Name, bool Available = true)
    {
        public override string ToString() => Available ? Name : $"{Name} (indisponível)";
    }

    private void RefreshMicrophones()
    {
        string? previous = (_cmbAudioMic.SelectedItem as AudioEndpointItem)?.Id;
        _cmbAudioMic.BeginUpdate();
        try
        {
            _cmbAudioMic.Items.Clear();
            _cmbAudioMic.Items.Add(new AudioEndpointItem("", "Nenhum (desativado)"));
            using var devices = new MMDeviceEnumerator();
            foreach (var device in devices.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active))
            {
                using (device) _cmbAudioMic.Items.Add(new AudioEndpointItem(device.ID, device.FriendlyName));
            }
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException)
        { Debug.WriteLine($"Dispositivos de áudio: {ex.Message}"); }
        finally { _cmbAudioMic.EndUpdate(); }

        if (previous != null && _cmbAudioMic.Items.OfType<AudioEndpointItem>().FirstOrDefault(item => item.Id == previous) is { } retained)
            _cmbAudioMic.SelectedItem = retained;
        else SelectConfiguredMicrophone();
    }

    private void SelectConfiguredMicrophone()
    {
        if (_cmbAudioMic == null || _cmbAudioMic.Items.Count == 0) return;
        var settings = JsonConfigService.Settings;
        var items = _cmbAudioMic.Items.OfType<AudioEndpointItem>();
        if (settings.RecorderMicId is string id)
        {
            var device = items.FirstOrDefault(item => item.Id == id);
            if (device != null) _cmbAudioMic.SelectedItem = device;
            else
            {
                var missing = new AudioEndpointItem(id, settings.RecorderMicDevice, Available: false);
                _cmbAudioMic.Items.Add(missing);
                _cmbAudioMic.SelectedItem = missing;
            }
            return;
        }

        string name = settings.RecorderMicDevice;
        var legacy = items.FirstOrDefault(item => item.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            ?? items.FirstOrDefault(item => item.Id.Length > 0 && name.Length > 0 &&
                item.Name.StartsWith(name.TrimEnd(), StringComparison.OrdinalIgnoreCase));
        _cmbAudioMic.SelectedIndex = legacy != null ? _cmbAudioMic.Items.IndexOf(legacy) :
            name.StartsWith("Nenhum", StringComparison.OrdinalIgnoreCase) ? 0 : Math.Min(1, _cmbAudioMic.Items.Count - 1);
    }

    private RecorderAudioOptions ResolveRecordingAudio()
    {
        var settings = JsonConfigService.Settings;
        var device = _cmbAudioMic.SelectedItem as AudioEndpointItem;
        if (device is { Available: false }) throw new InvalidOperationException("O microfone selecionado está indisponível. Atualize a lista e escolha uma entrada ativa.");
        string? mic = device?.Id is { Length: > 0 } id ? id : null;
        if (!_chkSeparateAudio.Checked && !settings.RecorderEmbedAudio &&
            (_chkAudioLoopback.Checked || mic != null || settings.RecorderSplitProcessAudio))
            throw new InvalidOperationException("Em Faixas de áudio, escolha Mix no AVI ou WAVs separados.");
        uint? pid = null;
        if (settings.RecorderSplitProcessAudio)
        {
            string name = settings.RecorderAudioProcessName ?? "";
            var chosen = _cmbTargetWindow.SelectedItem as WindowItem;
            var window = name.Length == 0
                ? (_cmbCaptureSource.SelectedItem is SourceItem { Kind: SourceKind.SpecificWindow } ? chosen : null)
                : chosen?.ProcessName.Equals(name, StringComparison.OrdinalIgnoreCase) == true ? chosen
                : _cmbTargetWindow.Items.OfType<WindowItem>().FirstOrDefault(item => item.ProcessName.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (window == null || !IsWindow(window.Handle) || GetWindowThreadProcessId(window.Handle, out uint processId) == 0 || processId == 0)
                throw new InvalidOperationException("Abra o aplicativo escolhido e atualize a lista de janelas antes de gravar a faixa separada.");
            try
            {
                using var process = Process.GetProcessById((int)processId);
                if (!process.ProcessName.Equals(window.ProcessName, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("A janela do aplicativo mudou. Atualize a lista de janelas.");
            }
            catch (ArgumentException)
            { throw new InvalidOperationException("O aplicativo escolhido foi fechado. Atualize a lista de janelas."); }
            pid = processId;
        }
        return new(_chkAudioLoopback.Checked, mic, _chkSeparateAudio.Checked, settings.RecorderEmbedAudio, pid);
    }

    private void ConfigureAudioTracks()
    {
        if (_isRecording || _startingRecording) return;
        var settings = JsonConfigService.Settings;
        using var dialog = new Form
        {
            Text = "Faixas de áudio", StartPosition = FormStartPosition.CenterParent, ClientSize = new Size(448, 246),
            FormBorderStyle = FormBorderStyle.FixedDialog, ShowInTaskbar = false, MinimizeBox = false, MaximizeBox = false
        };
        var embed = new ThemedCheckBox { Text = "Incluir mix estéreo no AVI", Bounds = new Rectangle(14, 15, 418, 25), Checked = settings.RecorderEmbedAudio };
        var split = new ThemedCheckBox { Text = "Salvar cada fonte em um WAV separado", Bounds = new Rectangle(14, 47, 418, 25), Checked = _chkSeparateAudio.Checked };
        var process = new ThemedCheckBox { Text = "Separar o áudio de um aplicativo ou jogo", Bounds = new Rectangle(14, 83, 418, 25),
            Checked = settings.RecorderSplitProcessAudio };
        var apps = new ComboBox { Bounds = new Rectangle(14, 112, 418, 26), DropDownStyle = ComboBoxStyle.DropDownList,
            AccessibleName = "Aplicativo para capturar em separado", Enabled = process.Checked };
        apps.Items.Add(new AudioEndpointItem("", "Janela escolhida em Vídeo"));
        apps.Items.AddRange(_cmbTargetWindow.Items.OfType<WindowItem>().DistinctBy(item => item.ProcessName, StringComparer.OrdinalIgnoreCase)
            .Select(item => new AudioEndpointItem(item.ProcessName, item.ToString())).ToArray());
        string saved = settings.RecorderAudioProcessName ?? "";
        if (saved.Length > 0 && !apps.Items.OfType<AudioEndpointItem>().Any(item => item.Id == saved))
            apps.Items.Add(new AudioEndpointItem(saved, $"{saved}.exe (fechado)"));
        apps.SelectedItem = apps.Items.OfType<AudioEndpointItem>().FirstOrDefault(item => item.Id == saved);
        var hint = new Label
        {
            Text = "Ao separar um aplicativo, a faixa do PC grava os demais sons. O microfone usa a entrada escolhida no gravador.",
            Bounds = new Rectangle(14, 146, 418, 39)
        };
        var cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Bounds = new Rectangle(14, 203, 106, 28) };
        var apply = new Button { Text = "Aplicar", DialogResult = DialogResult.OK, Bounds = new Rectangle(326, 203, 106, 28), Tag = "theme-primary" };
        process.CheckedChanged += (_, _) => apps.Enabled = process.Checked;
        dialog.Controls.AddRange([embed, split, process, apps, hint, cancel, apply]);
        dialog.AcceptButton = apply;
        dialog.CancelButton = cancel;
        PanelTheme.Apply(dialog);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        settings.RecorderEmbedAudio = embed.Checked;
        settings.RecorderSeparateAudio = _chkSeparateAudio.Checked = split.Checked;
        settings.RecorderSplitProcessAudio = process.Checked;
        settings.RecorderAudioProcessName = (apps.SelectedItem as AudioEndpointItem)?.Id ?? "";
        JsonConfigService.SaveSettings();
        ProfileManagerService.SaveCurrentToActiveProfile();
    }
}
