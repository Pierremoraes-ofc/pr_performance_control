using Master.Controls;
using Master.Models;
using Master.Services;

namespace Master.Forms;

public partial class DesktopHudEditorForm
{
    private GroupBox _effectsGroup = null!;
    private GroupBox _sensorsGroup = null!;
    private Button _effectsExpander = null!;
    private ComboBox _sensorSelector = null!;
    private Panel _sensorDetails = null!;
    private bool _effectsExpanded;
    private bool _sensorsExpanded;
    private bool _refreshingSensorName;
    private bool EditingTransparentDesign => _desktopCard == null && _shortcutBar == null &&
        _config?.GraphStyle is HudGraphStyle.MediaPlayer or HudGraphStyle.AudioWave;

    private static ThemedScrollPanel AddEditorScroll(Panel parent, int height)
    {
        var scroll = new ThemedScrollPanel();
        scroll.Content.Size = new Size(452, height);
        parent.Controls.Add(scroll);
        return scroll;
    }

    private void ArrangeShortcutAppearance()
    {
        bool bar = _shortcutBar != null;
        bool card = _desktopCard != null;
        _btnTabModel.Visible = !card;
        _btnTabDisplay.Width = _btnTabColors.Width = _btnTabDimensions.Width = card ? 150 : 112;
        _btnTabColors.Left = card ? 155 : 232;
        _btnTabDimensions.Left = card ? 310 : 348;
        foreach (Control child in _displayScroll.Content.Controls)
        {
            if (child == _effectsExpander || child == _effectsGroup) continue;
            child.Visible = EditingTransparentDesign ? child == _txtTitle || child == _chkTopMost || child == _chkFrozen ||
                child is Label && child.Top == 12 : card ? child == _chkShowTitle || child == _chkShowValues ||
                child == _chkShowBorder || child == _chkTopMost : !bar || child == _chkShowBorder || child == _chkTopMost;
        }
        _btnTabModel.Text = bar ? "Layout" : "▣ Modelo";
        _tip.SetToolTip(_btnTabModel, bar ? "Posição, ampliação e imagens dos atalhos" : "Seleção e configurações do modelo");
        _lblTitle.Text = card ? "APARÊNCIA DO CARD" : bar ? "APARÊNCIA DA BARRA" : "CONFIGURAÇÕES WIDGET";
        _chkShowBorder.Top = bar ? 12 : card ? 40 : 96;
        _chkTopMost.Top = bar ? 12 : card || EditingTransparentDesign ? 40 : 124;
        _chkFrozen.Top = EditingTransparentDesign ? 40 : 124;
        _chkTopMost.Left = bar || card ? 255 : 10;
        _chkShowTitle.Top = card ? 12 : 68;
        _chkShowValues.Top = card ? 12 : 68;
        _effectsExpander.Top = bar ? 45 : card ? 70 : 151;
        _effectsGroup.Top = _effectsExpander.Top + 33;
        _chkShowValues.Text = card ? "Exibir estado" : "Exibir Valores %";
        foreach (Control child in _pnlDimContent.Controls)
            child.Visible = EditingTransparentDesign ? child.Top < 32 :
                (!(bar || card) || (child.Top is not 200 and not 202)) && (!bar || child.Top >= 32);
        _pnlDimContent.Height = EditingTransparentDesign ? 40 : 275;
        _dimensionsScroll.RefreshScroll();
    }

    private void BuildEffectsSection()
    {
        _effectsExpander = new Button { Text = "Configurar efeitos  ▸", Location = new Point(10, 151), Size = new Size(203, 24) };
        _effectsExpander.Click += (_, _) =>
        {
            _effectsExpanded = !_effectsExpanded;
            LayoutEffectsSection(_effectsExpanded);
        };
        _effectsGroup = new GroupBox { Text = "Efeitos", Location = new Point(10, 184), Width = 432, Visible = false };
        _displayScroll.Content.Controls.AddRange([_effectsExpander, _effectsGroup]);
    }

    private void BindInlineSections()
    {
        _displayScroll.SetOffset(0);
        _modelScroll.SetOffset(0);
        _colorsScroll.SetOffset(0);
        _dimensionsScroll.SetOffset(0);
        _effectsExpanded = _config is { EnableHoverGlowEffect: true } or { EnableBreathingEffect: true } or { EnableBadContactEffect: true };
        BuildEffectRows();
        LayoutEffectsSection(false);
        _sensorsExpanded = false;
        _sensorsGroup.Visible = false;
        _sensorSettingsButton!.Text = "Editar campos e sensores  ▸";
        _modelScroll.Content.Height = 212;
        _sensorSelector.Items.Clear();
        if (_config == null) return;
        foreach (var series in _config.Series)
            _sensorSelector.Items.Add(SensorName(series));
        if (_sensorSelector.Items.Count > 0) _sensorSelector.SelectedIndex = 0;
    }

    private void LayoutEffectsSection(bool reveal)
    {
        _effectsExpander.Text = _effectsExpanded ? "Configurar efeitos  ▾" : "Configurar efeitos  ▸";
        _effectsExpander.Visible = !EditingTransparentDesign;
        _effectsGroup.Visible = !EditingTransparentDesign && _effectsExpanded;
        _displayScroll.Content.Height = EditingTransparentDesign ? 75 :
            _effectsExpanded ? _effectsGroup.Bottom + 10 : _effectsExpander.Bottom + 1;
        if (reveal) _displayScroll.Reveal(_effectsExpander);
    }

    private void BuildEffectRows()
    {
        if (_config == null) return;
        var config = _config;
        ClearSection(_effectsGroup);

        HudEffectTarget[] targets = [HudEffectTarget.Chart, HudEffectTarget.Text, HudEffectTarget.Border];
        string[] headings = [_desktopCard != null ? "Ícone / nível" : _shortcutBar == null ? "Gráfico / barra" : "Ícones", "Textos", "Moldura"];
        int[] x = [219, 309, 383];
        for (int i = 0; i < headings.Length; i++)
            _effectsGroup.Controls.Add(new Label { Text = headings[i], AutoSize = true, Location = new Point(x[i] - 29, 21) });

        void EffectRow(string name, int y, bool enabled, HudEffectTarget? previous, Action<bool> enable, Action<HudEffectTarget> set)
        {
            var toggle = CreateCheck(name, enabled, 10, y, value =>
            {
                enable(value);
                _pnlPreview.Invalidate();
            });
            var selected = config.GetEffectTargets(previous);
            var boxes = new CheckBox[targets.Length];
            for (int column = 0; column < targets.Length; column++)
            {
                var box = CreateCheck("", selected.HasFlag(targets[column]), x[column], y, _ =>
                {
                    HudEffectTarget selection = HudEffectTarget.None;
                    for (int i = 0; i < boxes.Length; i++)
                        if (boxes[i].Checked) selection |= targets[i];
                    set(selection);
                    _pnlPreview.Invalidate();
                });
                box.Size = new Size(16, 18);
                box.AutoSize = false;
                box.Enabled = enabled;
                box.AccessibleName = $"{name} · {headings[column]}";
                boxes[column] = box;
                _effectsGroup.Controls.Add(box);
            }
            toggle.CheckedChanged += (_, _) =>
            {
                foreach (var box in boxes) box.Enabled = toggle.Checked;
            };
            _effectsGroup.Controls.Add(toggle);
        }

        EffectRow("Brilho ao passar o mouse", 41, config.EnableHoverGlowEffect, config.HoverGlowTargets,
            value => config.EnableHoverGlowEffect = value, value => config.HoverGlowTargets = value);
        EffectRow("Respiração pulsante", 66, config.EnableBreathingEffect, config.BreathingTargets,
            value => config.EnableBreathingEffect = value, value => config.BreathingTargets = value);
        EffectRow("Mau contato", 91, config.EnableBadContactEffect, config.BadContactTargets,
            value => config.EnableBadContactEffect = value, value => config.BadContactTargets = value);

        void Interval(string name, int y, int current, Action<int> change)
        {
            _effectsGroup.Controls.Add(new Label { Text = name, AutoSize = true, Location = new Point(10, y + 3) });
            var minutes = new NumericUpDown { Location = new Point(183, y), Width = 55, Maximum = 60, Value = current / 60 };
            var seconds = new NumericUpDown { Location = new Point(286, y), Width = 50, Maximum = 59, Value = current % 60 };
            minutes.AccessibleName = $"{name} em minutos";
            seconds.AccessibleName = $"{name} em segundos";
            _effectsGroup.Controls.AddRange([minutes, seconds,
                new Label { Text = "min", AutoSize = true, Location = new Point(244, y + 3) },
                new Label { Text = "s", AutoSize = true, Location = new Point(342, y + 3) }]);
            void Commit()
            {
                int total = (int)minutes.Value * 60 + (int)seconds.Value;
                change(Math.Max(1, total));
            }
            minutes.ValueChanged += (_, _) => Commit();
            seconds.ValueChanged += (_, _) => Commit();
            minutes.Validated += (_, _) => { if (minutes.Value == 0 && seconds.Value == 0) seconds.Value = 1; };
            seconds.Validated += (_, _) => { if (minutes.Value == 0 && seconds.Value == 0) seconds.Value = 1; };
        }
        Interval("Intervalo da respiração", 122, config.GetBreathingIntervalSeconds(), value => config.BreathingIntervalSeconds = value);
        Interval("Intervalo do mau contato", 151, config.GetFlickerIntervalSeconds(), value => config.FlickerIntervalSeconds = value);
        _effectsGroup.Controls.Add(CreateCheck("Variar intervalo do mau contato", config.RandomizeFlickerInterval, 10, 181,
            value => config.RandomizeFlickerInterval = value, "Acrescenta uma variação aleatória de até 15% a cada intervalo."));
        _effectsGroup.Height = 212;
        PanelTheme.Apply(_effectsGroup);
    }

    private void BuildSensorsSection()
    {
        _sensorsGroup = new GroupBox { Text = "Campos e sensores", Location = new Point(10, 215), Width = 432, Visible = false };
        _sensorSelector = new ComboBox { Location = new Point(12, 21), Width = 402, DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "Selecionar sensor" };
        _sensorDetails = new Panel { Location = new Point(12, 52), Width = 402, BackColor = Color.Transparent };
        _sensorSelector.SelectedIndexChanged += (_, _) => { if (!_refreshingSensorName) RefreshSensorDetails(); };
        _sensorsGroup.Controls.AddRange([_sensorSelector, _sensorDetails]);
        _modelScroll.Content.Controls.Add(_sensorsGroup);
    }

    private void ToggleSensorsSection()
    {
        _sensorsExpanded = !_sensorsExpanded;
        RefreshSensorDetails();
        if (_sensorsExpanded) _modelScroll.Reveal(_sensorSettingsButton!);
    }

    private void RefreshSensorDetails()
    {
        if (_sensorsGroup == null || _config == null) return;
        bool table = _config.GraphStyle == HudGraphStyle.TextTableConky;
        bool graph = (int)_config.GraphStyle < (int)HudGraphStyle.TextTableConky;
        _sensorsGroup.Visible = _sensorsExpanded && (table || graph);
        _sensorSettingsButton!.Text = _sensorsExpanded && (table || graph)
            ? "Editar campos e sensores  ▾" : "Editar campos e sensores  ▸";
        if (!_sensorsExpanded || (!table && !graph) || _sensorSelector.SelectedIndex < 0)
        {
            _modelScroll.Content.Height = 212;
            return;
        }

        ClearSection(_sensorDetails);
        int index = _sensorSelector.SelectedIndex;
        var series = _config.Series[index];
        int y = 0;
        void Check(string text, bool value, Action<bool> changed)
        {
            _sensorDetails.Controls.Add(CreateCheck(text, value, 0, y, state =>
            {
                changed(state);
                _pnlPreview.Invalidate();
            }));
            y += 24;
        }
        void Swatch(string text, Func<Color> get, Action<string> set, Action? reset = null)
        {
            var row = MakeColorButton(text, get, hex => { set(hex); RebuildColorRows(); }, reset == null ? null : () => { reset(); RebuildColorRows(); });
            row.SetBounds(0, y, 395, 25);
            _sensorDetails.Controls.Add(row);
            y += 27;
        }

        var sources = HudSensorCatalog.ForCategory(_config.Category)
            .Where(choice => choice.Id != "none")
            .DistinctBy(choice => choice.Id)
            .ToList();
        if (sources.Count > 0)
        {
            _sensorDetails.Controls.Add(new Label { Text = "Sensor", Location = new Point(0, y + 4), AutoSize = true });
            var source = new ComboBox
            {
                Location = new Point(65, y), Width = 337, DropDownStyle = ComboBoxStyle.DropDownList,
                AccessibleName = "Alterar sensor de origem"
            };
            if (sources.All(choice => choice.Id != series.SensorId))
                sources.Insert(0, new HudSensorCatalog.Choice(series.SensorId, SensorName(series)));
            source.Items.AddRange(sources.Cast<object>().ToArray());
            source.SelectedIndex = sources.FindIndex(choice => choice.Id == series.SensorId);
            source.SelectionChangeCommitted += (_, _) =>
            {
                if (source.SelectedItem is not HudSensorCatalog.Choice choice || choice.Id == series.SensorId) return;
                if (string.IsNullOrWhiteSpace(series.Label) || series.Label == series.SensorId ||
                    series.Label == DesktopHudManager.ResolveSensorLabel(series.SensorId))
                    series.Label = DesktopHudManager.ResolveSensorLabel(choice.Id);
                series.SensorId = choice.Id;
                series.MaxValue = DesktopHudManager.ResolveSensorScale(choice.Id);
                _refreshingSensorName = true;
                try
                {
                    _sensorSelector.Items[index] = SensorName(series);
                    _sensorSelector.SelectedIndex = index;
                }
                finally { _refreshingSensorName = false; }
                BeginInvoke(() =>
                {
                    if (IsDisposed || _config?.Series.ElementAtOrDefault(index) != series) return;
                    RefreshSensorDetails();
                    RebuildColorRows();
                    _pnlPreview.Invalidate();
                });
            };
            _sensorDetails.Controls.Add(source);
            y += 29;
        }

        Check("Exibir este sensor no widget", series.IsVisible, value => series.IsVisible = value);
        _sensorDetails.Controls.Add(new Label { Text = "Rótulo", Location = new Point(0, y + 4), AutoSize = true });
        var label = new TextBox { Text = series.Label, Location = new Point(65, y), Width = 337 };
        label.TextChanged += (_, _) => { series.Label = label.Text; _pnlPreview.Invalidate(); };
        label.Validated += (_, _) =>
        {
            string name = SensorName(series);
            if (Equals(_sensorSelector.Items[index], name)) return;
            _refreshingSensorName = true;
            try
            {
                int selected = _sensorSelector.SelectedIndex;
                _sensorSelector.Items[index] = name;
                if (selected == index) _sensorSelector.SelectedIndex = index;
            }
            finally { _refreshingSensorName = false; }
            RebuildColorRows();
        };
        _sensorDetails.Controls.Add(label);
        y += 27;
        Check("Mostrar rótulo", series.ShowLabel, value => series.ShowLabel = value);
        Check("Mostrar valor", series.ShowValue, value => series.ShowValue = value);

        if (graph)
        {
            _sensorDetails.Controls.Add(new Label { Text = "Máximo da escala", Location = new Point(0, y + 4), AutoSize = true });
            var scale = new NumericUpDown { Location = new Point(138, y), Width = 139, DecimalPlaces = 2, Minimum = .01m, Maximum = 1000000000m };
            scale.Value = float.IsFinite(series.MaxValue) ? (decimal)Math.Clamp((double)series.MaxValue, .01, 1000000000) : 100;
            scale.ValueChanged += (_, _) => { series.MaxValue = (float)scale.Value; _pnlPreview.Invalidate(); };
            _sensorDetails.Controls.Add(scale);
            y += 27;
        }
        if (series.SensorId == "cpu_spec_name")
            Check("Usar nome compacto do processador", series.CompactProcessorName, value => series.CompactProcessorName = value);
        if (series.SensorId == "cpu_cores_threads")
        {
            Check("Mostrar núcleos", series.ShowCoreCount, value => series.ShowCoreCount = value);
            Check("Mostrar threads", series.ShowThreadCount, value => series.ShowThreadCount = value);
        }

        Swatch("Cor do sensor", series.GetColor, hex => series.ColorHex = hex);
        Color labelFallback = table ? HudWidgetConfig.ReadColor(_config.TextLabelColorHex, Color.LightSkyBlue)
            : _config.GetElementColor(HudColorRole.LegendLabel, _config.GetTitleColor());
        Color valueFallback = table ? HudWidgetConfig.ReadColor(_config.TextValueColorHex, Color.White)
            : _config.GetElementColor(HudColorRole.LegendValue, _config.GetTitleColor());
        Swatch("Cor do rótulo", () => HudWidgetConfig.ReadColor(series.LabelColorHex, labelFallback),
            hex => series.LabelColorHex = hex, () => series.LabelColorHex = null);
        Swatch("Cor do valor", () => HudWidgetConfig.ReadColor(series.ValueColorHex, table && _config.TextUseSeriesColors ? series.GetColor() : valueFallback),
            hex => series.ValueColorHex = hex, () => series.ValueColorHex = null);
        if (HasChartFill(_config.GraphStyle))
            Swatch("Cor do preenchimento", () => HudWidgetConfig.ReadColor(series.FillColorHex,
                    _config.GetElementColor(HudColorRole.ChartFill, series.GetColor())),
                hex => series.FillColorHex = hex, () => series.FillColorHex = null);

        _sensorDetails.Height = y + 2;
        _sensorsGroup.Height = _sensorDetails.Bottom + 8;
        _modelScroll.Content.Height = _sensorsGroup.Bottom + 10;
        PanelTheme.Apply(_sensorsGroup);
    }

    private static string SensorName(HudSeriesConfig series) => series.SensorId == "theme-fixed"
        ? "Sensor perdido · selecione a origem"
        : string.IsNullOrWhiteSpace(series.Label) ? DesktopHudManager.ResolveSensorLabel(series.SensorId) : series.Label;

    private static void ClearSection(Control section)
    {
        while (section.Controls.Count > 0)
        {
            var child = section.Controls[0];
            section.Controls.RemoveAt(0);
            child.Dispose();
        }
    }
}
