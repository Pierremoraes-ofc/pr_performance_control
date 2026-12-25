using Master.Models;

namespace Master.Forms;

public partial class DesktopHudEditorForm
{
    private Panel _pnlAnalogClock = null!;
    private Panel _pnlDecorativePanel = null!;
    private Panel _pnlMediaPlayer = null!;
    private Panel _pnlAudioWave = null!;
    private ComboBox _panelShape = null!;
    private NumericUpDown _panelRotation = null!;
    private NumericUpDown _panelTaper = null!;
    private NumericUpDown _panelAngle = null!;
    private NumericUpDown _panelColorCount = null!;
    private CheckBox _clockSeconds = null!;
    private CheckBox _clockNumbers = null!;
    private CheckBox _clockMinuteMarks = null!;
    private CheckBox _mediaArc = null!;
    private CheckBox _mediaWave = null!;
    private CheckBox _mediaPlayerName = null!;
    private CheckBox _mediaOnlyWhilePlaying = null!;
    private NumericUpDown _waveBass = null!;
    private NumericUpDown _waveMid = null!;
    private NumericUpDown _waveTreble = null!;
    private NumericUpDown _waveGate = null!;
    private NumericUpDown _waveBarWidth = null!;

    private void BuildExtraModelControls(Panel parent)
    {
        _pnlAnalogClock = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };
        _clockSeconds = CreateCheck("Ponteiro dos segundos", true, 10, 10, value => Change(config => config.DateTimeShowSeconds = value));
        _clockNumbers = CreateCheck("Números das horas", true, 10, 37, value => Change(config => config.ClockShowNumbers = value));
        _clockMinuteMarks = CreateCheck("Marcações dos minutos", true, 10, 64, value => Change(config => config.ClockShowMinuteMarks = value));
        _pnlAnalogClock.Controls.AddRange([_clockSeconds, _clockNumbers, _clockMinuteMarks]);

        _pnlDecorativePanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };
        _panelShape = Choice("Forma", 10, 8, 130, ["Retângulo", "Quadrado", "Triângulo", "Trapézio", "Losango", "Elipse"]);
        _panelRotation = Number("Rotação da forma (°)", 154, 8, 110, 0, 359);
        _panelTaper = Number("Recuo do trapézio (%)", 290, 8, 69, 0, 48);
        _panelAngle = Number("Ângulo do gradiente (°)", 10, 64, 110, 0, 359);
        _panelColorCount = Number("Quantidade de cores", 154, 64, 90, 2, 8);
        var editColors = new Button { Text = "Editar cores…", Location = new Point(290, 88), Size = new Size(136, 26) };
        editColors.Click += (_, _) => SwitchTab(2);
        _pnlDecorativePanel.Controls.Add(editColors);
        _pnlMediaPlayer = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };
        _mediaArc = CreateCheck("Arco de progresso", true, 10, 10, value => Change(config => config.MediaShowArc = value));
        _mediaWave = CreateCheck("Onda de áudio", false, 10, 37, value => Change(config => config.MediaShowWave = value));
        _mediaPlayerName = CreateCheck("Nome do player detectado", false, 10, 64, value => Change(config => config.MediaShowPlayerName = value));
        _mediaOnlyWhilePlaying = CreateCheck("Mostrar somente durante a reprodução", false, 10, 91,
            value => Change(config => config.MediaOnlyWhilePlaying = value));
        var mediaColors = new Button { Text = "Cor do design", Location = new Point(215, 10), Size = new Size(132, 27) };
        mediaColors.Click += (_, _) => SwitchTab(2);
        var mediaDimensions = new Button { Text = "Tamanho", Location = new Point(215, 44), Size = new Size(132, 27) };
        mediaDimensions.Click += (_, _) => SwitchTab(3);
        _pnlMediaPlayer.Controls.AddRange([_mediaArc, _mediaWave, _mediaPlayerName, _mediaOnlyWhilePlaying, mediaColors, mediaDimensions]);
        _pnlAudioWave = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };
        _waveBass = WaveGain("Graves (%)", 10, (config, value) => config.AudioWaveBassGain = value);
        _waveMid = WaveGain("Médios (%)", 120, (config, value) => config.AudioWaveMidGain = value);
        _waveTreble = WaveGain("Agudos (%)", 230, (config, value) => config.AudioWaveTrebleGain = value);
        _waveGate = WaveNumber("Gate (dB)", 10, 64, HudWidgetConfig.MinAudioWaveGateDb, HudWidgetConfig.MaxAudioWaveGateDb,
            HudWidgetConfig.DefaultAudioWaveGateDb, 1, (config, value) => config.AudioWaveGateDb = value,
            "O gate se ajusta ao volume recente da música. -60 dB mostra mais detalhes e -6 dB destaca apenas os picos.");
        _waveBarWidth = WaveNumber("Espessura (px)", 120, 64, 1, HudWidgetConfig.MaxAudioWaveBarWidth,
            HudWidgetConfig.DefaultAudioWaveBarWidth, 1, (config, value) => config.AudioWaveBarWidth = value,
            "Espessura de cada barra, sem alterar o tamanho do widget.");
        var waveColors = new Button { Text = "Cor da onda", Location = new Point(230, 87), Size = new Size(99, 27) };
        waveColors.Click += (_, _) => SwitchTab(2);
        var waveDimensions = new Button { Text = "Tamanho", Location = new Point(336, 87), Size = new Size(88, 27) };
        waveDimensions.Click += (_, _) => SwitchTab(3);
        _pnlAudioWave.Controls.AddRange([waveColors, waveDimensions]);
        parent.Controls.AddRange([_pnlAnalogClock, _pnlDecorativePanel, _pnlMediaPlayer, _pnlAudioWave]);

        _panelShape.SelectedIndexChanged += (_, _) =>
        {
            Change(config => config.PanelShape = (HudPanelShape)_panelShape.SelectedIndex);
            RefreshPanelShapeFields();
        };
        _panelRotation.ValueChanged += (_, _) => Change(config => config.PanelShapeRotation = (int)_panelRotation.Value);
        _panelTaper.ValueChanged += (_, _) => Change(config => config.PanelTaperPercent = (int)_panelTaper.Value);
        _panelAngle.ValueChanged += (_, _) => Change(config => config.PanelGradientAngle = (int)_panelAngle.Value);
        _panelColorCount.ValueChanged += (_, _) =>
        {
            if (_loadingConfig || _config == null) return;
            _config.PanelColorCount = (int)_panelColorCount.Value;
            RebuildColorRows();
            _pnlPreview.Invalidate();
        };

        ComboBox Choice(string label, int x, int y, int width, string[] choices)
        {
            AddCaption(label, x, y);
            var control = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(x, y + 24), Width = width, AccessibleName = label };
            control.Items.AddRange(choices);
            _pnlDecorativePanel.Controls.Add(control);
            return control;
        }

        NumericUpDown Number(string label, int x, int y, int width, int min, int max)
        {
            AddCaption(label, x, y);
            var control = new NumericUpDown { Minimum = min, Maximum = max, Location = new Point(x, y + 24), Width = width, AccessibleName = label };
            _pnlDecorativePanel.Controls.Add(control);
            return control;
        }

        void AddCaption(string text, int x, int y)
        {
            _pnlDecorativePanel.Controls.Add(new Label { Text = text, AutoSize = true, Location = new Point(x, y), Font = SystemFonts.MessageBoxFont! });
        }

        NumericUpDown WaveGain(string name, int x, Action<HudWidgetConfig, int> apply) =>
            WaveNumber(name, x, 10, 0, HudWidgetConfig.MaxAudioWaveGain, 100, 5, apply,
                "0% oculta a faixa visual. Ajusta a altura dos picos que passam pelo gate.");

        NumericUpDown WaveNumber(string name, int x, int y, int minimum, int maximum, int initial, int step,
            Action<HudWidgetConfig, int> apply, string tooltip)
        {
            var label = new Label { Text = name, AutoSize = true, Location = new Point(x, y), Font = SystemFonts.MessageBoxFont! };
            var control = new NumericUpDown
            {
                Location = new Point(x, y + 24), Width = 88, Minimum = minimum, Maximum = maximum,
                Value = initial, Increment = step, AccessibleName = name
            };
            _tip.SetToolTip(control, tooltip);
            control.ValueChanged += (_, _) => Change(config => apply(config, (int)control.Value));
            _pnlAudioWave.Controls.AddRange([label, control]);
            return control;
        }

        void Change(Action<HudWidgetConfig> apply)
        {
            if (_loadingConfig || _config == null) return;
            apply(_config);
            _pnlPreview.Invalidate();
        }
    }

    private void BindExtraModelControls()
    {
        if (_config == null) return;
        _panelShape.SelectedIndex = Math.Clamp((int)_config.PanelShape, 0, _panelShape.Items.Count - 1);
        _panelRotation.Value = Math.Clamp(_config.PanelShapeRotation, 0, 359);
        _panelTaper.Value = Math.Clamp(_config.PanelTaperPercent, 0, 48);
        _panelAngle.Value = Math.Clamp(_config.PanelGradientAngle, 0, 359);
        _panelColorCount.Value = _config.GradientColorCount;
        _chkDateTimeSeconds.Checked = _config.DateTimeShowSeconds;
        _clockSeconds.Checked = _config.DateTimeShowSeconds;
        _clockNumbers.Checked = _config.ClockShowNumbers;
        _clockMinuteMarks.Checked = _config.ClockShowMinuteMarks;
        _mediaArc.Checked = _config.MediaShowArc;
        _mediaWave.Checked = _config.MediaShowWave;
        _mediaPlayerName.Checked = _config.MediaShowPlayerName;
        _mediaOnlyWhilePlaying.Checked = _config.MediaOnlyWhilePlaying;
        _waveBass.Value = Math.Clamp(_config.AudioWaveBassGain, 0, HudWidgetConfig.MaxAudioWaveGain);
        _waveMid.Value = Math.Clamp(_config.AudioWaveMidGain, 0, HudWidgetConfig.MaxAudioWaveGain);
        _waveTreble.Value = Math.Clamp(_config.AudioWaveTrebleGain, 0, HudWidgetConfig.MaxAudioWaveGain);
        _waveGate.Value = Math.Clamp(_config.AudioWaveGateDb, HudWidgetConfig.MinAudioWaveGateDb, HudWidgetConfig.MaxAudioWaveGateDb);
        _waveBarWidth.Value = Math.Clamp(_config.AudioWaveBarWidth, 1, HudWidgetConfig.MaxAudioWaveBarWidth);
    }

    private void RefreshPanelShapeFields()
    {
        _panelTaper.Enabled = _config?.PanelShape == HudPanelShape.Trapezoid;
    }
}
