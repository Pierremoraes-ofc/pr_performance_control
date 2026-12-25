using Master.Models;
using Master.Services;

namespace Master.Controls;

internal sealed partial class GameMonitorControl
{
    private readonly GameHudGrid _stylePreview = new() { Dock = DockStyle.Fill };
    private readonly NumericUpDown _backgroundOpacity = new() { Minimum = 0, Maximum = 100, Dock = DockStyle.Fill };
    private readonly CheckBox _boldValues = new() { Text = "Valores em negrito", Dock = DockStyle.Fill };
    private readonly ComboBox _valueFont = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly ComboBox _colorTarget = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly Button _color = new() { Text = "Escolher cor…", Dock = DockStyle.Fill, Tag = "theme-fixed" };
    private const string FpsColor = "Destaque do FPS atual", BackgroundColor = "Fundo", LabelColor = "Rótulos";
    private static readonly GameHudMetric[] PreviewMetrics = GameHudMetrics.Catalog
        .Where(metric => metric.Id is "fps" or "frameMs" or "gpuTemp" or "cpuTemp").ToArray();

    private Control BuildAppearanceEditor()
    {
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 5 };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 53));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 47));
        foreach (int height in new[] { 108, 26, 31, 31, 32 })
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        _colorTarget.Items.AddRange(new object[] { FpsColor, BackgroundColor, LabelColor });
        _colorTarget.Items.AddRange(GameHudMetrics.Catalog.Select(metric => metric.Section).Distinct().Cast<object>().ToArray());
        _colorTarget.SelectedIndex = 0;
        _valueFont.Items.AddRange(["Consolas", "Segoe UI", "Arial", "Tahoma", "Verdana", "Courier New"]);
        panel.Controls.Add(_stylePreview, 0, 0);
        panel.SetColumnSpan(_stylePreview, 2);
        panel.Controls.Add(new Label { Text = "Opacidade do fundo (%)", Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft }, 0, 1);
        panel.Controls.Add(new Label { Text = "Fonte dos valores", Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft }, 1, 1);
        panel.Controls.Add(_backgroundOpacity, 0, 2);
        panel.Controls.Add(_valueFont, 1, 2);
        panel.Controls.Add(_colorTarget, 0, 3);
        panel.Controls.Add(_color, 1, 3);
        panel.Controls.Add(_boldValues, 0, 4);
        var restore = new Button { Text = "Restaurar aparência", Dock = DockStyle.Fill };
        panel.Controls.Add(restore, 1, 4);
        _backgroundOpacity.ValueChanged += (_, _) => SaveAppearance(style => style.BackgroundOpacity = (int)_backgroundOpacity.Value);
        _boldValues.CheckedChanged += (_, _) => SaveAppearance(style => style.Bold = _boldValues.Checked);
        _valueFont.SelectedIndexChanged += (_, _) =>
        {
            if (_valueFont.SelectedItem is string name) SaveAppearance(style => style.FontFamily = name);
        };
        _colorTarget.SelectedIndexChanged += (_, _) => { UpdateColorButton(); UpdateStylePreview(); };
        _color.Click += (_, _) => ChooseHudColor();
        restore.Click += (_, _) =>
        {
            HudSettings.Appearance = new();
            LoadAppearanceEditor();
            JsonConfigService.SaveSettings();
        };
        return panel;
    }

    private void LoadAppearanceEditor()
    {
        _loadingSettings = true;
        var style = HudSettings.Appearance;
        _backgroundOpacity.Value = Math.Clamp(style.BackgroundOpacity, 0, 100);
        _boldValues.Checked = style.Bold;
        _valueFont.SelectedItem = style.FontFamily;
        _loadingSettings = false;
        ApplyAppearance();
    }

    private void SaveAppearance(Action<GameHudAppearance> change)
    {
        if (_loadingSettings) return;
        change(HudSettings.Appearance);
        ApplyAppearance();
        JsonConfigService.SaveSettings();
    }

    private void ApplyAppearance()
    {
        var style = HudSettings.Appearance;
        _dashboard.SetAppearance(style);
        _stylePreview.SetAppearance(style);
        UpdateStylePreview();
        _overlay?.ApplyAppearance(style);
        UpdateColorButton();
    }

    private void UpdateStylePreview()
    {
        bool group = _colorTarget.SelectedIndex >= 3;
        var metrics = group ? GameHudMetrics.Catalog.Where(metric => metric.Section == (string?)_colorTarget.SelectedItem).Take(4).ToArray()
            : PreviewMetrics;
        _stylePreview.UpdateContent(_values ?? PreviewValues(), metrics);
    }

    private static GameHudValues PreviewValues() => new(new GameCaptureSnapshot(new("preview", null, null),
        new(null, 0, 0, 0, 120, null, 8.333, null, null, null), null, new(0, null, null, null, null, null), 0),
        null, null, [], []);

    private Color SelectedHudColor()
    {
        var style = HudSettings.Appearance;
        string target = _colorTarget.SelectedItem as string ?? FpsColor;
        Color group = GameHudGrid.SectionColor(target == FpsColor ? "Desempenho" : target);
        return target switch
        {
            BackgroundColor => HudWidgetConfig.ReadColor(style.Background, Color.FromArgb(11, 15, 25)),
            LabelColor => HudWidgetConfig.ReadColor(style.Labels, Color.FromArgb(162, 178, 194)),
            FpsColor => HudWidgetConfig.ReadColor(style.FpsHighlight,
                HudWidgetConfig.ReadColor(style.GroupColors?.GetValueOrDefault("Desempenho"), group)),
            _ => HudWidgetConfig.ReadColor(style.GroupColors?.GetValueOrDefault(target), group)
        };
    }

    private void UpdateColorButton()
    {
        _color.BackColor = SelectedHudColor();
        _color.ForeColor = PanelTheme.On(_color.BackColor);
        _color.FlatStyle = FlatStyle.Flat;
    }

    private void ChooseHudColor()
    {
        using var picker = new ColorDialog { Color = SelectedHudColor(), FullOpen = true };
        if (picker.ShowDialog(this) != DialogResult.OK || _colorTarget.SelectedItem is not string target) return;
        string hex = $"#{picker.Color.R:X2}{picker.Color.G:X2}{picker.Color.B:X2}";
        SaveAppearance(style =>
        {
            switch (target)
            {
                case BackgroundColor: style.Background = hex; break;
                case LabelColor: style.Labels = hex; break;
                case FpsColor: style.FpsHighlight = hex; break;
                default: (style.GroupColors ??= new())[target] = hex; break;
            }
        });
    }

    private void ShowDiagnosis()
    {
        var reference = HudSettings.Analysis ?? new();
        using var form = new Form { Text = "Diagnóstico da captura", StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(574, 404), MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false };
        var controls = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 59, Padding = new Padding(8), WrapContents = false };
        var fps = Number("Meta de FPS", reference.TargetFps, 1, 1000, 0);
        var vram = Number("VRAM recomendada (GiB)", reference.RecommendedVramGiB, 0, 512, 1);
        var ram = Number("RAM recomendada (GiB)", reference.RecommendedRamGiB, 0, 512, 1);
        var assess = new Button { Text = "Analisar", Width = 105, Height = 29, Margin = new Padding(8, 17, 0, 0), Tag = "theme-primary" };
        controls.Controls.Add(assess);
        var results = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Margin = new Padding(8) };
        form.Controls.Add(results);
        form.Controls.Add(controls);
        form.AcceptButton = assess;
        assess.Click += (_, _) => Evaluate(save: true);
        PanelTheme.Apply(form);
        Evaluate(save: false);
        form.ShowDialog(this);

        NumericUpDown Number(string name, decimal value, decimal minimum, decimal maximum, int decimals)
        {
            var group = new Panel { Width = 140, Height = 46 };
            group.Controls.Add(new Label { Text = name, Dock = DockStyle.Top, Height = 17 });
            var field = new NumericUpDown { Width = 120, Top = 18, Minimum = minimum, Maximum = maximum,
                DecimalPlaces = decimals, Increment = decimals == 0 ? 1 : .5m, Value = Math.Clamp(value, minimum, maximum), AccessibleName = name };
            group.Controls.Add(field);
            controls.Controls.Add(group);
            return field;
        }

        void Evaluate(bool save)
        {
            reference = new((int)fps.Value, vram.Value, ram.Value);
            if (save) { HudSettings.Analysis = reference; JsonConfigService.SaveSettings(); }
            var diagnosis = (_session ?? _lastCompletedSession)?.Diagnose(reference);
            if (diagnosis == null)
            {
                results.Text = "Inicie o monitoramento para avaliar uma sessão. Os campos de VRAM e RAM são opcionais. Use 0 para omitir a comparação.";
                return;
            }
            string Render(double? value, string unit) => value.HasValue ? $"{value:0.##} {unit}" : "indisponível";
            results.Lines =
            [
                diagnosis.Grade,
                $"FPS médio {Render(diagnosis.AverageFps, "FPS")}   ·   1% low {Render(diagnosis.Low1Fps, "FPS")}",
                $"{diagnosis.MeasuredFrames:N0} quadros válidos   ·   {diagnosis.HardwareSamples:N0} amostras de hardware",
                "",
                $"GPU 3D do jogo {Render(diagnosis.MeanGameGpu3dPercent, "%")}   ·   GPU ocupada {Render(diagnosis.MeanGpuBusyMs, "ms/quadro")}",
                $"CPU ocupada {Render(diagnosis.MeanCpuBusyMs, "ms/quadro")}",
                $"Pico GPU {Render(diagnosis.PeakGpuWatts, "W")} / {Render(diagnosis.PeakGpuTemperatureC, "°C")}   ·   Pico CPU {Render(diagnosis.PeakCpuWatts, "W")}",
                $"Pico de VRAM do jogo {Render(diagnosis.PeakGameVramGiB, "GiB")}   ·   Capacidade {Render(diagnosis.DedicatedVramGiB, "GiB")}",
                $"Pico de RAM do sistema {Render(diagnosis.PeakRamUsedGiB, "GiB")}   ·   Capacidade {Render(diagnosis.RamGiB, "GiB")}",
                "",
                .. diagnosis.Findings
            ];
        }
    }
}
