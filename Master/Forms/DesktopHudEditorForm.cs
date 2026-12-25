using Master.Controls;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using FontAwesome.Sharp;
using Master.Models;
using Master.Services;
using Master.Services.Hardware;

namespace Master.Forms
{
    public partial class DesktopHudEditorForm : Form
    {
        private HudWidgetConfig? _config;
        private bool _loadingConfig;
        private DesktopHudWidgetForm? _previewWidget;
        private Button? _sensorSettingsButton;
        private Action? _onSaved;

        private Panel _panelTop = null!;
        private IconPictureBox _iconHeader = null!;
        private Label _lblTitle = null!;
        private Label _lblInfo = null!;
        private IconButton _btnClose = null!;

        private bool _dragging;
        private Point _dragCursor;
        private Point _dragForm;

        public Action? OnCloseRequested;

        private TextBox _txtTitle = null!;
        private ComboBox _cmbStyle = null!;
        private CheckBox _chkShowTitle = null!;
        private CheckBox _chkShowBoxes = null!;
        private CheckBox _chkShowLabels = null!;
        private CheckBox _chkShowValues = null!;
        private CheckBox _chkReversed = null!;
        private CheckBox _chkTopMost = null!;
        private CheckBox _chkFrozen = null!;

        private TrackBar _tbThickness = null!;
        private Label _lblThicknessVal = null!;
        private TrackBar _tbOpacity = null!;
        private Label _lblOpacityVal = null!;
        private NumericUpDown _nudWidth = null!;
        private NumericUpDown _nudHeight = null!;

        // Fundo Glass / Vidro Embaçado
        private CheckBox _chkGlassEffect = null!;
        private ComboBox _cbGlassType = null!;
        private TrackBar _tbGlassBlur = null!;
        private Label _lblGlassBlurVal = null!;

        // Cantos Arredondados
        private TrackBar _tbCornerRadius = null!;
        private Label _lblCornerRadiusVal = null!;

        private ThemedScrollPanel _displayScroll = null!;
        private ThemedScrollPanel _modelScroll = null!;
        private ThemedScrollPanel _colorsScroll = null!;
        private ThemedScrollPanel _dimensionsScroll = null!;
        private Panel _pnlColorsContent = null!;
        private Panel _pnlDimContent = null!;
        private int _activeEditorTab;
        private ShortcutBarConfig? _shortcutBar;
        private DesktopCardConfig? _desktopCard;
        private Action<HudWidgetConfig>? _saveCardAppearance;
        private Action<ShortcutBarConfig>? _saveShortcutAppearance;

        private Panel _pnlPreview = null!;
        private System.Windows.Forms.Timer? _previewTimer;
        private ToolTip _tip = null!;

        // Abas de Configuração
        private Panel _pnlTabBar = null!;
        private Button _btnTabDisplay = null!;
        private Button _btnTabModel = null!;
        private Button _btnTabColors = null!;
        private Button _btnTabDimensions = null!;

        private Panel _pnlTabContainer = null!;
        private Panel _pnlTabDisplay = null!;
        private Panel _pnlTabModel = null!;
        private Panel _pnlTabColors = null!;
        private Panel _pnlTabDimensions = null!;


        private CheckBox _chkShowBorder = null!;
        private CheckBox _chkTextDividers = null!;
        private ComboBox _cmbLegendPosition = null!;
        private ComboBox _cmbTitlePosition = null!;
        private CheckBox _chkLegendWrap = null!;

        private TrackBar _tbBorderThickness = null!;
        private Label _lblBorderThicknessVal = null!;
        private TrackBar _tbBorderOpacity = null!;
        private Label _lblBorderOpacityVal = null!;

        // Contêiner de Personalização Específica do Modelo
        private Panel _pnlModelCustomContainer = null!;

        // 1. Radar / Spider Chart
        private Panel _pnlRadarCustom = null!;
        private ComboBox _cmbRadarSides = null!;
        private TrackBar _tbRadarRotation = null!;
        private Label _lblRadarRotVal = null!;
        private CheckBox _chkRadarSeparateRotation = null!;
        private TrackBar _tbRadarSeriesOffset = null!;
        private Label _lblRadarOffsetVal = null!;

        // 2. Circle Progress & Radial Gauges
        private Panel _pnlCircleGaugeCustom = null!;
        private ComboBox _cmbGaugeStart = null!;
        private ComboBox _cmbGaugeSweep = null!;
        private ComboBox _cmbGaugeDirection = null!;
        private ComboBox _cmbGaugeMode = null!;
        private ComboBox _cmbGaugeSpacing = null!;

        // 3. Barra de Progresso Linear
        private Panel _pnlLinearBarCustom = null!;
        private ComboBox _cmbBarMode = null!;
        private ComboBox _cmbBarCorners = null!;
        private CheckBox _chkBarMarkers = null!;
        private CheckBox _chkBarInnerValues = null!;

        // 4. Barras Verticais / Colunas
        private Panel _pnlVerticalBarCustom = null!;
        private ComboBox _cmbVerticalSegments = null!;
        private ComboBox _cmbVerticalMode = null!;
        private CheckBox _chkVerticalPeak = null!;

        // 5. Gauges & Velocímetros (180°, 240°, Full Gauge)
        private Panel _pnlGaugeNeedleCustom = null!;
        private CheckBox _chkGaugeNeedle = null!;
        private CheckBox _chkGaugeTicks = null!;
        private ComboBox _cmbGaugeAngle = null!;

        // 6. Lollipop Plot
        private Panel _pnlLollipopCustom = null!;
        private ComboBox _cmbLollipopSize = null!;
        private ComboBox _cmbLollipopOrientation = null!;
        private CheckBox _chkLollipopGlow = null!;

        // 7. Donut / Pie / Coxcomb
        private Panel _pnlDonutPieCustom = null!;
        private TrackBar _tbDonutHole = null!;
        private Label _lblDonutHoleVal = null!;
        private TrackBar _tbPieRotation = null!;
        private Label _lblPieRotationVal = null!;

        // 8. Curvas Suaves / Spline / Waveform / VU
        private Panel _pnlSplineWaveCustom = null!;
        private ComboBox _cmbSplineTension = null!;
        private ComboBox _cmbVuBlocks = null!;
        private CheckBox _chkVertexDots = null!;
        private CheckBox _chkFilledArea = null!;

        // 9. Tabela de Texto Conky (Linux Style)
        private Panel _pnlConkyCustom = null!;
        private ComboBox _cmbConkyFontFamily = null!;
        private ComboBox _cmbConkyFontSize = null!;
        private CheckBox _chkConkyAutoScale = null!;
        private CheckBox _chkConkyBold = null!;
        private CheckBox _chkConkyItalic = null!;
        private CheckBox _chkConkyUnderline = null!;
        private CheckBox _chkConkyStrikeout = null!;
        private CheckBox _chkConkyUpperCase = null!;
        private CheckBox _chkConkyUseSeriesColors = null!;
        private CheckBox _chkConkyShowDividers = null!;
        private ComboBox _cmbConkyLineSpacing = null!;
        private ComboBox _cmbConkyAlign = null!;

        // 10. Relógio Digital & Data
        private Panel _pnlDateTimeCustom = null!;
        private CheckBox _chkDateTime24Hour = null!;
        private CheckBox _chkDateTimeSeconds = null!;
        private CheckBox _chkDateTimeStackHourMinute = null!;
        private ComboBox _cmbDateTimeFontFamily = null!;
        private ComboBox _cmbDateTimeFontSize = null!;
        private CheckBox _chkDateTimeAutoScale = null!;
        private CheckBox _chkDateTimeBold = null!;
        private CheckBox _chkDateTimeItalic = null!;
        private CheckBox _chkDateTimeUnderline = null!;
        private CheckBox _chkDateTimeStrikeout = null!;
        private CheckBox _chkDateTimeUpperCase = null!;
        private ComboBox _cmbDateTimeAlign = null!;
        private ComboBox _cmbDateTimeLineSpacing = null!;
        private CheckBox _chkDateTimeShowTime = null!;
        private CheckBox _chkDateTimeShowDay = null!;
        private CheckBox _chkDateTimeShowDate = null!;

        private static string[]? _systemFontFamilies;
        private static string[] GetSystemFontFamilies()
        {
            if (_systemFontFamilies == null)
            {
                try
                {
                    _systemFontFamilies = FontFamily.Families
                        .Select(f => f.Name)
                        .Where(n => !string.IsNullOrWhiteSpace(n))
                        .Distinct()
                        .OrderBy(n => n)
                        .ToArray();
                }
                catch
                {
                    _systemFontFamilies = new[] { "Segoe UI", "Consolas", "Cascadia Code", "Source Code Pro", "Arial", "Impact", "Tahoma", "Verdana", "Trebuchet MS", "Lucida Console" };
                }
            }
            return _systemFontFamilies;
        }

        // 11. Calendário Mensal
        private Panel _pnlCalendarCustom = null!;
        private CheckBox _chkCalDividers = null!;

        // 12. Previsão do Tempo
        private Panel _pnlWeatherCustom = null!;
        private ComboBox _cmbWeatherDays = null!;
        private TextBox _txtWeatherCity = null!;
        private CheckBox _chkWeatherShowIcons = null!;
        private CheckBox _chkWeatherShowMinMax = null!;
        private CheckBox _chkWeatherShowPrecip = null!;
        private ComboBox _cmbWeatherUnit = null!;

        // 13. Anotações & Teclas de Atalho (Cheat Sheet)
        private Panel _pnlNotesCustom = null!;
        private ComboBox _cmbNotesDisplayMode = null!;
        private TextBox _txtNotesContent = null!;

        // 14. Logo PR Performance em ASCII
        private Panel _pnlAsciiLogoCustom = null!;
        private ComboBox _cmbAsciiVariant = null!;
        private CheckBox _chkAsciiLogoHeader = null!;

        public DesktopHudEditorForm()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.Manual;
            this.ShowInTaskbar = false;
            this.Size = new Size(480, 430);
            this.DoubleBuffered = true;

            InitializeComponents();
            this.Paint += DesktopHudEditorForm_Paint;
            this.Load += (s, e) => Cfg_Style();
            Master.Services.Hardware.SystemInfoService.OnSnapshotReady += OnSystemSnapshotReady;
        }

        public DesktopHudEditorForm(HudWidgetConfig config, Action onSaved) : this()
        {
            LoadConfig(config, onSaved);
        }

        public void LoadConfig(HudWidgetConfig config, Action onSaved) => LoadEditor(config, onSaved, null, null);

        internal void LoadShortcutBar(ShortcutBarConfig bar, Action<ShortcutBarConfig> save)
        {
            // The live bar can still be edited while its appearance preview is open.
            var preview = new ShortcutBarConfig
            {
                Name = bar.Name,
                Monitor = bar.Monitor,
                Edge = bar.Edge,
                Alignment = bar.Alignment,
                MagnifyOutsideBar = bar.MagnifyOutsideBar,
                IconSize = bar.IconSize,
                MagnifyIcons = bar.MagnifyIcons,
                IconMagnificationPercent = bar.IconMagnificationPercent,
                Margin = bar.Margin,
                Items = bar.Items.Select(item => new ShortcutBarItem
                {
                    Name = item.Name, Target = item.Target, IconPng = item.IconPng
                }).ToList()
            };
            LoadEditor(bar.Appearance, null, preview, save);
        }

        internal void LoadDesktopCard(DesktopCardConfig card, Action<HudWidgetConfig> save) =>
            LoadEditor(card.Appearance, null, null, null, card, save);

        private void LoadEditor(HudWidgetConfig config, Action? onSaved, ShortcutBarConfig? bar, Action<ShortcutBarConfig>? save,
            DesktopCardConfig? card = null, Action<HudWidgetConfig>? saveCard = null)
        {
            _desktopCard = card;
            _saveCardAppearance = saveCard;
            _shortcutBar = bar;
            _saveShortcutAppearance = save;
            _config = System.Text.Json.JsonSerializer.Deserialize<HudWidgetConfig>(
                System.Text.Json.JsonSerializer.Serialize(config))!;
            _onSaved = onSaved;
            _previewWidget?.Dispose();
            _previewWidget = card != null ? new DesktopCardForm(card, _config) :
                bar != null ? new ShortcutBarForm(bar, _config) : new DesktopHudWidgetForm(_config, isPreview: true);

            _loadingConfig = true;
            try
            {
                LoadEditorControls();
                BindExtraModelControls();
            }
            finally
            {
                _loadingConfig = false;
            }
            UpdateModelCustomVisibility();
            ArrangeShortcutAppearance();
            BindShortcutLayout();
            BindInlineSections();
            RebuildColorRows();
            SwitchTab(EditingTransparentDesign ? 1 : 0);
            _pnlPreview.Invalidate();
        }

        private void BindDimensions()
        {
            bool decorative = _config.GraphStyle == HudGraphStyle.DecorativePanel && _desktopCard == null && _shortcutBar == null;
            bool media = _config.GraphStyle == HudGraphStyle.MediaPlayer && _desktopCard == null && _shortcutBar == null;
            bool wave = _config.GraphStyle == HudGraphStyle.AudioWave && _desktopCard == null && _shortcutBar == null;
            _nudWidth.Minimum = _desktopCard != null ? 115 : decorative ? 60 :
                media ? DesktopHudWidgetForm.MediaMinimumWidth : wave ? DesktopHudWidgetForm.AudioWaveMinimumWidth : 100;
            _nudHeight.Minimum = _desktopCard != null ? 96 : decorative ? 25 :
                media ? DesktopHudWidgetForm.MediaMinimumHeight : wave ? DesktopHudWidgetForm.AudioWaveMinimumHeight : 40;

            int maxWidth = _desktopCard != null ? 600 : decorative ? HudWidgetConfig.MaxDecorativePanelDimension : 900;
            int maxHeight = _desktopCard != null ? 420 : decorative ? HudWidgetConfig.MaxDecorativePanelDimension : 600;
            _nudWidth.Maximum = Math.Max(maxWidth, _config.Width);
            _nudHeight.Maximum = Math.Max(maxHeight, _config.Height);
            _nudWidth.Value = Math.Max(_config.Width, _nudWidth.Minimum);
            _nudHeight.Value = Math.Max(_config.Height, _nudHeight.Minimum);
        }

        private void LoadEditorControls()
        {
            if (_config == null) return;

            _lblInfo.Text = (_shortcutBar?.Name ?? _config.Title).ToUpperInvariant();
            _txtTitle.Text = _config.Title;
            _cmbStyle.SelectedIndex = Math.Clamp((int)_config.GraphStyle, 0, _cmbStyle.Items.Count - 1);

            _chkShowTitle.Checked = _config.ShowTitle;
            _chkShowBoxes.Checked = _config.ShowLegendBoxes;
            _chkShowLabels.Checked = _config.ShowLabels;
            _chkShowValues.Checked = _config.ShowValues;
            _chkReversed.Checked = _config.IsReversed;
            _chkTopMost.Checked = _config.IsTopMost;
            _chkFrozen.Checked = _config.IsFrozen;
            _chkShowBorder.Checked = _config.ShowBorder;
            _chkTextDividers.Checked = _config.TextShowDividers;
            _cmbLegendPosition.SelectedIndex = Math.Clamp(_config.LegendPosition, 0, 3);
            _cmbTitlePosition.SelectedIndex = Math.Clamp(_config.TitlePosition, 0, 8);
            _chkLegendWrap.Checked = _config.LegendWrap;

            BindDimensions();

            _tbThickness.Value = Math.Clamp((int)Math.Round(_config.LineThickness), _tbThickness.Minimum, _tbThickness.Maximum);
            _lblThicknessVal.Text = $"{_config.LineThickness:0.#} px";

            _tbBorderThickness.Value = Math.Clamp(_config.BorderThickness, _tbBorderThickness.Minimum, _tbBorderThickness.Maximum);
            _lblBorderThicknessVal.Text = $"{_config.BorderThickness} px";

            _tbBorderOpacity.Value = Math.Clamp((int)_config.BorderOpacity, _tbBorderOpacity.Minimum, _tbBorderOpacity.Maximum);
            _lblBorderOpacityVal.Text = $"{(int)(_config.BorderOpacity / 255f * 100)}%";

            _tbOpacity.Value = Math.Clamp((int)_config.AreaOpacity, _tbOpacity.Minimum, _tbOpacity.Maximum);
            _lblOpacityVal.Text = $"{(int)(_config.AreaOpacity / 255f * 100)}%";

            // Fundo Glass / Vidro
            _chkGlassEffect.Checked = _config.EnableGlassEffect;
            _cbGlassType.SelectedIndex = Math.Clamp(_config.GlassEffectType, 0, _cbGlassType.Items.Count - 1);
            _cbGlassType.Enabled = _config.EnableGlassEffect;
            _tbGlassBlur.Value = Math.Clamp(_config.GlassBlurLevel, _tbGlassBlur.Minimum, _tbGlassBlur.Maximum);
            _lblGlassBlurVal.Text = $"{_config.GlassBlurLevel}%";

            // Cantos Arredondados
            _tbCornerRadius.Value = Math.Clamp(_config.BorderCornerRadius, _tbCornerRadius.Minimum, _tbCornerRadius.Maximum);
            _lblCornerRadiusVal.Text = $"{_config.BorderCornerRadius} px";

            _dimensionsScroll.RefreshScroll();

            // 1. Radar
            int sideIndex = _config.RadarSides switch
            {
                3 => 1,
                4 => 2,
                5 => 3,
                6 => 4,
                7 => 5,
                8 => 6,
                12 => 7,
                _ => 0
            };
            if (_cmbRadarSides.Items.Count > sideIndex)
                _cmbRadarSides.SelectedIndex = sideIndex;

            _tbRadarRotation.Value = Math.Clamp((int)_config.RadarRotationAngle, 0, 360);
            _lblRadarRotVal.Text = $"{_tbRadarRotation.Value}°";
            _chkRadarSeparateRotation.Checked = _config.RadarSeparateSeriesRotation;
            _tbRadarSeriesOffset.Value = Math.Clamp((int)_config.RadarSeriesAngleOffset, 0, 90);
            _lblRadarOffsetVal.Text = $"{_tbRadarSeriesOffset.Value}°";

            // 2. Circle Progress & Radial Gauges
            _cmbGaugeStart.SelectedIndex = _config.GaugeStartAngle switch
            {
                0f => 1,
                90f => 2,
                180f => 3,
                _ => 0 // 270f
            };
            _cmbGaugeSweep.SelectedIndex = _config.GaugeSweepAngle switch
            {
                270f => 1,
                240f => 2,
                180f => 3,
                _ => 0 // 360f
            };
            _cmbGaugeDirection.SelectedIndex = _config.GaugeClockwise ? 0 : 1;
            _cmbGaugeMode.SelectedIndex = Math.Clamp(_config.GaugeMode, 0, 1);
            _cmbGaugeSpacing.SelectedIndex = _config.GaugeSpaceFraction > 0.35f ? 2 : (_config.GaugeSpaceFraction < 0.18f ? 0 : 1);

            // 3. Barra de Progresso Linear
            _cmbBarMode.SelectedIndex = Math.Clamp(_config.BarLayoutMode, 0, 2);
            _cmbBarCorners.SelectedIndex = _config.BarRoundedCorners ? 0 : 1;
            _chkBarMarkers.Checked = _config.BarShowMarkers;
            _chkBarInnerValues.Checked = _config.BarShowInnerValues;

            // 4. Barras Verticais / Colunas
            _cmbVerticalSegments.SelectedIndex = _config.BarSegments switch
            {
                8 => 1,
                12 => 2,
                16 => 3,
                24 => 4,
                _ => 0
            };
            _chkVerticalPeak.Checked = _config.BarShowPeakHold;
            _cmbVerticalMode.SelectedIndex = _config.BarLayoutMode == 1 ? 1 : 0;

            // 5. Gauges & Velocímetros
            _chkGaugeNeedle.Checked = _config.GaugeShowNeedle;
            _chkGaugeTicks.Checked = _config.GaugeShowTicks;
            _cmbGaugeAngle.SelectedIndex = _config.GaugeSweepAngle switch
            {
                180f => 0,
                240f => 1,
                _ => 2
            };

            // 6. Lollipop Plot
            _cmbLollipopSize.SelectedIndex = _config.LollipopMarkerSize switch
            {
                <= 5 => 0,
                >= 9 => 2,
                _ => 1
            };
            _cmbLollipopOrientation.SelectedIndex = Math.Clamp(_config.LollipopOrientation, 0, 1);
            _chkLollipopGlow.Checked = _config.LollipopGlowingMarker;

            // 7. Donut / Pie
            int holePct = (int)Math.Round(_config.DonutHoleFraction * 100);
            _tbDonutHole.Value = Math.Clamp(holePct, 0, 80);
            _lblDonutHoleVal.Text = $"{_tbDonutHole.Value}%";
            _tbPieRotation.Value = Math.Clamp((int)_config.PieRotationAngle, 0, 360);
            _lblPieRotationVal.Text = $"{_tbPieRotation.Value}°";

            // 8. Spline / Wave / VU
            _cmbSplineTension.SelectedIndex = _config.SplineTension switch
            {
                < 0.2f => 0,
                > 0.45f => 2,
                _ => 1
            };
            _cmbVuBlocks.SelectedIndex = _config.BarSegments switch
            {
                8 => 0,
                16 => 2,
                24 => 3,
                _ => 1
            };
            _chkVertexDots.Checked = _config.ShowVertexDots;
            _chkFilledArea.Checked = _config.FilledArea;

            // 9. Tabela de Texto Conky
            int fIdx = _cmbConkyFontFamily.Items.IndexOf(_config.TextFontFamily);
            _cmbConkyFontFamily.SelectedIndex = fIdx >= 0 ? fIdx : 0;
            _cmbConkyFontSize.SelectedIndex = _config.TextFontSize switch
            {
                <= 8.5f => 0,
                <= 9.2f => 1,
                <= 10.2f => 2,
                <= 11.5f => 3,
                <= 13f => 4,
                _ => 5
            };
            _chkConkyBold.Checked = _config.TextFontStyleBold;
            _chkConkyItalic.Checked = _config.TextFontItalic;
            _chkConkyUnderline.Checked = _config.TextFontUnderline;
            _chkConkyStrikeout.Checked = _config.TextFontStrikeout;
            _chkConkyAutoScale.Checked = _config.TextAutoScaleFont;
            _chkConkyUpperCase.Checked = _config.TextForceUpperCase;
            _chkConkyUseSeriesColors.Checked = _config.TextUseSeriesColors;
            _chkConkyShowDividers.Checked = _config.TextShowDividers;
            _cmbConkyLineSpacing.SelectedIndex = _config.TextLineSpacing switch
            {
                <= 2 => 0,
                <= 4 => 1,
                <= 6 => 2,
                <= 8 => 3,
                _ => 4
            };
            _cmbConkyAlign.SelectedIndex = Math.Clamp(_config.TextValueAlign, 0, 1);

            // 10. Relógio Digital & Data
            _chkDateTime24Hour.Checked = _config.DateTime24HourFormat;
            _chkDateTimeSeconds.Checked = _config.DateTimeShowSeconds;
            _chkDateTimeStackHourMinute.Checked = _config.DateTimeStackHourMinute;
            _chkDateTimeAutoScale.Checked = _config.DateTimeAutoScaleFont;
            _chkDateTimeBold.Checked = _config.DateTimeFontBold;
            _chkDateTimeItalic.Checked = _config.DateTimeFontItalic;
            _chkDateTimeUnderline.Checked = _config.DateTimeFontUnderline;
            _chkDateTimeStrikeout.Checked = _config.DateTimeFontStrikeout;
            _chkDateTimeUpperCase.Checked = _config.DateTimeForceUpperCase;
            int dtFIdx = _cmbDateTimeFontFamily.Items.IndexOf(_config.DateTimeFontFamily);
            _cmbDateTimeFontFamily.SelectedIndex = dtFIdx >= 0 ? dtFIdx : 0;
            _cmbDateTimeFontSize.SelectedIndex = _config.DateTimeFontSize switch
            {
                <= 0 => 0,
                <= 14 => 1,
                <= 18 => 2,
                <= 22 => 3,
                <= 26 => 4,
                <= 32 => 5,
                _ => 6
            };
            _cmbDateTimeAlign.SelectedIndex = Math.Clamp(_config.DateTimeTextAlign, 0, 2);
            _cmbDateTimeLineSpacing.SelectedIndex = _config.DateTimeLineSpacing switch
            {
                <= 0 => 0,
                <= 2 => 1,
                <= 4 => 2,
                <= 6 => 3,
                <= 8 => 4,
                _ => 5
            };
            _chkDateTimeShowTime.Checked = _config.DateTimeShowTime;
            _chkDateTimeShowDay.Checked = _config.DateTimeShowDayOfWeek;
            _chkDateTimeShowDate.Checked = _config.DateTimeShowDate;

            // 11. Calendário Mensal
            _chkCalDividers.Checked = _config.TextShowDividers;

            // 12. Previsão do Tempo
            _cmbWeatherDays.SelectedIndex = Math.Clamp(_config.WeatherDaysCount - 1, 0, 6);
            _txtWeatherCity.Text = _config.WeatherCity ?? "";
            _chkWeatherShowIcons.Checked = _config.WeatherShowIcons;
            _chkWeatherShowMinMax.Checked = _config.WeatherShowMinMax;
            _chkWeatherShowPrecip.Checked = _config.WeatherShowPrecipitation;
            _cmbWeatherUnit.SelectedIndex = string.Equals(_config.WeatherUnit, "°F", StringComparison.OrdinalIgnoreCase) ? 1 : 0;

            // 13. Anotações & Teclas de Atalho (Cheat Sheet)
            _cmbNotesDisplayMode.SelectedIndex = Math.Clamp(_config.NotesDisplayMode, 0, _cmbNotesDisplayMode.Items.Count - 1);
            _txtNotesContent.Text = _config.NotesRawText ?? "";
            // 14. Logo PR Performance em ASCII
            _cmbAsciiVariant.SelectedIndex = Math.Clamp(_config.AsciiLogoVariant, 0, _cmbAsciiVariant.Items.Count - 1);
            _chkAsciiLogoHeader.Checked = _config.ShowAsciiLogoHeader;

        }

        private void UpdateModelCustomVisibility()
        {
            if (_config == null) return;

            if (_sensorSettingsButton != null)
                _sensorSettingsButton.Visible = _config.Series.Count > 0 && (int)_config.GraphStyle <= (int)HudGraphStyle.TextTableConky;
            if (_pnlRadarCustom != null) _pnlRadarCustom.Visible = (_config.GraphStyle == HudGraphStyle.RadarSpider);
            if (_pnlCircleGaugeCustom != null) _pnlCircleGaugeCustom.Visible = (_config.GraphStyle == HudGraphStyle.CircleProgress);
            if (_pnlLinearBarCustom != null) _pnlLinearBarCustom.Visible = (_config.GraphStyle == HudGraphStyle.LinearProgressBar);
            if (_pnlVerticalBarCustom != null) _pnlVerticalBarCustom.Visible = (_config.GraphStyle == HudGraphStyle.VerticalProgressBar);
            if (_pnlGaugeNeedleCustom != null) _pnlGaugeNeedleCustom.Visible = (_config.GraphStyle is HudGraphStyle.HalfGauge or HudGraphStyle.ArcGauge240 or HudGraphStyle.FullCircularGauge);
            if (_pnlLollipopCustom != null) _pnlLollipopCustom.Visible = (_config.GraphStyle == HudGraphStyle.Lollipop);
            if (_pnlDonutPieCustom != null) _pnlDonutPieCustom.Visible = (_config.GraphStyle is HudGraphStyle.DonutChart or HudGraphStyle.PieChart or HudGraphStyle.Coxcomb);
            if (_pnlSplineWaveCustom != null) _pnlSplineWaveCustom.Visible = (_config.GraphStyle is HudGraphStyle.SmoothLine or HudGraphStyle.AreaGradient or HudGraphStyle.Waveform or HudGraphStyle.DigitalStep or HudGraphStyle.Dots or HudGraphStyle.Bars or HudGraphStyle.Equalizer);
            if (_pnlConkyCustom != null) _pnlConkyCustom.Visible = (_config.GraphStyle == HudGraphStyle.TextTableConky);
            _pnlAnalogClock.Visible = _config.GraphStyle == HudGraphStyle.DateTimeAnalog;
            _pnlDecorativePanel.Visible = _config.GraphStyle == HudGraphStyle.DecorativePanel;
            _pnlMediaPlayer.Visible = _config.GraphStyle == HudGraphStyle.MediaPlayer;
            _pnlAudioWave.Visible = _config.GraphStyle == HudGraphStyle.AudioWave;
            RefreshPanelShapeFields();
            if (_pnlDateTimeCustom != null) _pnlDateTimeCustom.Visible = (_config.GraphStyle == HudGraphStyle.DateTimeDigital);
            if (_pnlCalendarCustom != null) _pnlCalendarCustom.Visible = (_config.GraphStyle == HudGraphStyle.CalendarMonth);
            if (_pnlWeatherCustom != null) _pnlWeatherCustom.Visible = (_config.GraphStyle == HudGraphStyle.WeatherForecast);
            if (_pnlNotesCustom != null) _pnlNotesCustom.Visible = (_config.GraphStyle == HudGraphStyle.NotesCheatSheet);
            if (_pnlAsciiLogoCustom != null) _pnlAsciiLogoCustom.Visible = (_config.GraphStyle == HudGraphStyle.AsciiLogoNeofetch);
        }

        private void SwitchTab(int tabIndex)
        {
            _activeEditorTab = tabIndex;
            StyleEditorTabs();
            _pnlTabDisplay.Visible = tabIndex == 0;
            _pnlTabModel.Visible = tabIndex == 1 && _shortcutBar == null && _desktopCard == null;
            _shortcutLayoutPanel.Visible = tabIndex == 1 && _shortcutBar != null;
            _pnlTabColors.Visible = tabIndex == 2;
            _pnlTabDimensions.Visible = tabIndex == 3;
        }

        private void StyleEditorTabs()
        {
            Button[] tabs = [_btnTabDisplay, _btnTabModel, _btnTabColors, _btnTabDimensions];
            for (int i = 0; i < tabs.Length; i++) PanelTheme.StyleButton(tabs[i], i == _activeEditorTab);
        }

        private void InitializeComponents()
        {
            bool isDark = Master.biblioteca.DayNight == 1;
            Color fg = isDark ? Color.White : Color.Black;

            // 1. Cabeçalho Personalizado (Estilo ScreenRecorderPreviewForm)
            _panelTop = new Panel
            {
                Dock = DockStyle.Top,
                Height = 36,
                BackColor = isDark ? Color.FromArgb(40, 40, 40) : Color.FromArgb(224, 224, 224)
            };
            _panelTop.MouseDown += PanelTop_MouseDown;
            _panelTop.MouseMove += PanelTop_MouseMove;
            _panelTop.MouseUp += PanelTop_MouseUp;

            _iconHeader = new IconPictureBox
            {
                Location = new Point(8, 8),
                Size = new Size(20, 20),
                IconChar = IconChar.Sliders,
                IconSize = 18,
                IconColor = Color.FromArgb(0, 200, 255),
                BackColor = Color.Transparent,
                SizeMode = PictureBoxSizeMode.CenterImage
            };
            _iconHeader.MouseDown += PanelTop_MouseDown;
            _iconHeader.MouseMove += PanelTop_MouseMove;
            _iconHeader.MouseUp += PanelTop_MouseUp;

            _lblTitle = new Label
            {
                Location = new Point(32, 8),
                Size = new Size(200, 20),
                Font = new Font("Source Code Pro", 9.5F, FontStyle.Bold),
                ForeColor = fg,
                Text = "CONFIGURAÇÕES WIDGET",
                TextAlign = ContentAlignment.MiddleLeft
            };
            _lblTitle.MouseDown += PanelTop_MouseDown;
            _lblTitle.MouseMove += PanelTop_MouseMove;
            _lblTitle.MouseUp += PanelTop_MouseUp;

            _lblInfo = new Label
            {
                Location = new Point(230, 8),
                Size = new Size(210, 20),
                Font = new Font("Segoe UI", 8F),
                ForeColor = Color.Gray,
                Text = "",
                TextAlign = ContentAlignment.MiddleRight
            };

            _btnClose = new IconButton
            {
                Location = new Point(448, 7),
                Size = new Size(24, 22),
                FlatStyle = FlatStyle.Flat,
                IconChar = IconChar.Xmark,
                IconSize = 14,
                IconColor = fg,
                Cursor = Cursors.Hand
            };
            _btnClose.FlatAppearance.BorderSize = 0;
            _btnClose.Click += (s, e) =>
            {
                OnCloseRequested?.Invoke();
                this.Hide();
            };

            _panelTop.Controls.Add(_iconHeader);
            _panelTop.Controls.Add(_lblTitle);
            _panelTop.Controls.Add(_lblInfo);
            _panelTop.Controls.Add(_btnClose);
            this.Controls.Add(_panelTop);

            // 2. Painel de Pré-visualização Ampliado no Topo (106px de altura)
            var grpPreview = new GroupBox
            {
                Text = "Pré-visualização em Tempo Real",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = Master.biblioteca.borderColor,
                Location = new Point(10, 36),
                Size = new Size(460, 106)
            };

            _pnlPreview = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(18, 18, 22)
            };
            _pnlPreview.Paint += DrawPreview;
            _pnlPreview.MouseMove += (_, _) => { if (_shortcutBar != null) _pnlPreview.Invalidate(); };
            _pnlPreview.MouseLeave += (_, _) => { if (_shortcutBar != null) _pnlPreview.Invalidate(); };
            grpPreview.Controls.Add(_pnlPreview);
            this.Controls.Add(grpPreview);

            _previewTimer = new System.Windows.Forms.Timer { Interval = 500 };
            _previewTimer.Tick += (s, e) =>
            {
                if (!Visible || _config == null) return;
                bool animated = _config.EnableHoverGlowEffect || _config.EnableBreathingEffect || _config.EnableBadContactEffect ||
                    _config.GraphStyle == HudGraphStyle.AudioWave && DesktopAudioWave.Current.Length > 0;
                _previewTimer!.Interval = animated ? 40 : 500;
                _pnlPreview.Invalidate();
            };
            VisibleChanged += (s, e) =>
            {
                if (Visible) _previewTimer.Start();
                else _previewTimer.Stop();
            };

            // Instância Global de ToolTip
            _tip = new ToolTip
            {
                AutoPopDelay = 6000,
                InitialDelay = 250,
                ReshowDelay = 100,
                ShowAlways = true
            };
            _tip.SetToolTip(_btnClose, "Fechar configurações");
            _tip.SetToolTip(_iconHeader, "Configurações do Widget HUD");

            // 3. Barra de Abas (Custom Dark Tabs - 4 Abas)
            _pnlTabBar = new Panel
            {
                Location = new Point(10, 146),
                Size = new Size(460, 26),
                BackColor = Color.Transparent
            };

            _btnTabDisplay = CreateTabButton("📋 Geral", 0, 0, 112, "Título e opções gerais de exibição");
            _btnTabModel = CreateTabButton("📊 Modelo", 116, 1, 112, "Seleção do modelo e configurações visuais específicas");
            _btnTabColors = CreateTabButton("🎨 Cores", 232, 2, 112, "Personalize cores do título/textos, paletas e sensores");
            _btnTabDimensions = CreateTabButton("📐 Dimensões", 348, 3, 112, "Largura, altura, espessura da linha e opacidade");

            _pnlTabBar.Controls.Add(_btnTabDisplay);
            _pnlTabBar.Controls.Add(_btnTabModel);
            _pnlTabBar.Controls.Add(_btnTabColors);
            _pnlTabBar.Controls.Add(_btnTabDimensions);
            this.Controls.Add(_pnlTabBar);

            // 4. Contêiner dos Painéis de Conteúdo das Abas (Fundo Sólido Dark)
            _pnlTabContainer = new Panel
            {
                Location = new Point(10, 174),
                Size = new Size(460, 212),
                BackColor = Color.FromArgb(32, 32, 34)
            };

            // ABA 0: GERAL & OPÇÕES
            _pnlTabDisplay = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(32, 32, 34) };
            _displayScroll = AddEditorScroll(_pnlTabDisplay, 176);
            BuildDisplayTab(_displayScroll.Content, fg);
            BuildEffectsSection();
            _pnlTabContainer.Controls.Add(_pnlTabDisplay);

            // ABA 1: MODELO & PERSONALIZAÇÃO AVANÇADA
            _pnlTabModel = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(32, 32, 34), Visible = false };
            _modelScroll = AddEditorScroll(_pnlTabModel, 212);
            BuildModelTab(_modelScroll.Content, fg);
            BuildSensorsSection();
            _pnlTabContainer.Controls.Add(_pnlTabModel);
            BuildShortcutLayoutTab();

            // ABA 2: CORES & PALETAS
            _pnlTabColors = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(32, 32, 34), Visible = false };
            _colorsScroll = AddEditorScroll(_pnlTabColors, 0);
            _pnlColorsContent = _colorsScroll.Content;
            _pnlTabContainer.Controls.Add(_pnlTabColors);

            // ABA 3: DIMENSÕES & TAMANHO
            _pnlTabDimensions = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(32, 32, 34), Visible = false };
            BuildDimensionsTab(_pnlTabDimensions, fg);
            _pnlTabContainer.Controls.Add(_pnlTabDimensions);

            this.Controls.Add(_pnlTabContainer);

            // 5. Botões Inferiores Fixos
            var btnSave = new Button
            {
                Text = "💾 Salvar e Aplicar",
                Location = new Point(236, 392),
                Size = new Size(140, 30),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                BackColor = Color.FromArgb(0, 130, 65),
                ForeColor = Color.White
            };
            btnSave.Tag = "theme-primary";
            btnSave.FlatAppearance.BorderSize = 1;
            btnSave.FlatAppearance.BorderColor = Master.biblioteca.borderColor;
            _tip.SetToolTip(btnSave, "Salva as configurações e atualiza os widgets no desktop");
            btnSave.Click += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    if (_saveShortcutAppearance != null && _shortcutBar != null)
                    {
                        _shortcutBar.Appearance = _config;
                        _saveShortcutAppearance(_shortcutBar);
                        OnCloseRequested?.Invoke();
                        Hide();
                        return;
                    }
                    if (_saveCardAppearance != null)
                    {
                        _saveCardAppearance(_config);
                        OnCloseRequested?.Invoke();
                        Hide();
                        return;
                    }
                    var widgets = JsonConfigService.Settings.HudWidgets;
                    int index = widgets.FindIndex(widget => widget.Id == _config.Id);
                    if (index < 0) return;
                    var current = widgets[index];
                    _config.X = current.X;
                    _config.Y = current.Y;
                    _config.IsEnabled = current.IsEnabled;
                    widgets[index] = _config;
                    JsonConfigService.SaveSettings();
                    DesktopHudManager.SyncOpenWidgets();
                    _onSaved?.Invoke();
                }
                OnCloseRequested?.Invoke();
                this.Hide();
            };
            this.Controls.Add(btnSave);

            var btnCancel = new Button
            {
                Text = "Cancelar",
                Location = new Point(384, 392),
                Size = new Size(86, 30),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f),
                Cursor = Cursors.Hand,
                BackColor = isDark ? Color.FromArgb(50, 50, 50) : Color.FromArgb(210, 210, 210),
                ForeColor = fg
            };
            btnCancel.FlatAppearance.BorderSize = 1;
            _tip.SetToolTip(btnCancel, "Descartar alterações e fechar");
            btnCancel.Click += (s, e) =>
            {
                OnCloseRequested?.Invoke();
                this.Hide();
            };
            this.Controls.Add(btnCancel);
        }

        private Button CreateTabButton(string text, int x, int tabIdx, int width, string tooltip)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, 0),
                Size = new Size(width, 28),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                ForeColor = Color.White,
                BackColor = Color.FromArgb(45, 45, 48)
            };
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = Color.FromArgb(65, 65, 70);
            _tip.SetToolTip(btn, tooltip);
            btn.Click += (s, e) => SwitchTab(tabIdx);
            return btn;
        }

        private void BuildDisplayTab(Panel parent, Color fg)
        {
            // Linha 1: Título do Widget
            var lblT = new Label { Text = "Título do Widget:", Location = new Point(14, 12), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            parent.Controls.Add(lblT);

            _txtTitle = new TextBox { Location = new Point(130, 9), Width = 315, Font = new Font("Segoe UI", 9f) };
            _tip.SetToolTip(_txtTitle, "Nome do widget exibido no cabeçalho do HUD");
            _txtTitle.TextChanged += (s, e) => { if (!_loadingConfig && _config != null) { _config.Title = _txtTitle.Text; _lblInfo.Text = _config.Title.ToUpperInvariant(); _pnlPreview.Invalidate(); } };
            parent.Controls.Add(_txtTitle);

            // Linha 2: Posição das Informações e Posição do Título
            var lblPos = new Label { Text = "Posição Info:", Location = new Point(10, 40), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            parent.Controls.Add(lblPos);

            _cmbLegendPosition = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(88, 37),
                Width = 135,
                Font = new Font("Segoe UI", 8.5f)
            };
            _cmbLegendPosition.Items.Add("Topo (Horizontal)");
            _cmbLegendPosition.Items.Add("Esquerda (Vertical)");
            _cmbLegendPosition.Items.Add("Direita (Vertical)");
            _cmbLegendPosition.Items.Add("Inferior (Horizontal)");
            _tip.SetToolTip(_cmbLegendPosition, "Posicionamento das legendas e informações dos sensores");
            _cmbLegendPosition.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.LegendPosition = _cmbLegendPosition.SelectedIndex;
                    _pnlPreview.Invalidate();
                }
            };
            parent.Controls.Add(_cmbLegendPosition);

            var lblTitlePos = new Label { Text = "Posição Título:", Location = new Point(230, 40), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            parent.Controls.Add(lblTitlePos);

            _cmbTitlePosition = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(318, 37),
                Width = 127,
                Font = new Font("Segoe UI", 8.5f)
            };
            _cmbTitlePosition.Items.Add("↖️ Topo Esquerda");
            _cmbTitlePosition.Items.Add("⬆️ Topo Centro");
            _cmbTitlePosition.Items.Add("↗️ Topo Direita");
            _cmbTitlePosition.Items.Add("⬅️ Esquerda");
            _cmbTitlePosition.Items.Add("➡️ Direita");
            _cmbTitlePosition.Items.Add("↙️ Inf. Esquerda");
            _cmbTitlePosition.Items.Add("⬇️ Inf. Centro");
            _cmbTitlePosition.Items.Add("↘️ Inf. Direita");
            _cmbTitlePosition.Items.Add("🔗 Junto Sensores");
            _tip.SetToolTip(_cmbTitlePosition, "Posicionamento individual do título desacoplado dos sensores");
            _cmbTitlePosition.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.TitlePosition = _cmbTitlePosition.SelectedIndex;
                    _pnlPreview.Invalidate();
                }
            };
            parent.Controls.Add(_cmbTitlePosition);

            // Linha 3: Checkboxes Principais de Informações e Quebra de Linha
            _chkShowTitle = CreateCheck("Exibir Título", true, 10, 68, (chk) => { if (!_loadingConfig && _config != null) { _config.ShowTitle = chk; _pnlPreview.Invalidate(); } }, "Exibe ou oculta o título no widget");
            _chkShowLabels = CreateCheck("Exibir Rótulos", true, 115, 68, (chk) => { if (!_loadingConfig && _config != null) { _config.ShowLabels = chk; _pnlPreview.Invalidate(); } }, "Exibe os nomes de cada sensor (ex: C:, GPU)");
            _chkShowValues = CreateCheck("Exibir Valores %", true, 220, 68, (chk) => { if (!_loadingConfig && _config != null) { _config.ShowValues = chk; _pnlPreview.Invalidate(); } }, "Exibe valores percentuais em tempo real");
            _chkLegendWrap = CreateCheck("Quebra Auto", true, 340, 68, (chk) => { if (!_loadingConfig && _config != null) { _config.LegendWrap = chk; _pnlPreview.Invalidate(); } }, "Quebra legendas para nova linha ao invés de cortar");

            // Linha 4: Caixinhas, Moldura e Linhas Divisórias
            _chkShowBoxes = CreateCheck("Caixinhas (■)", true, 10, 96, (chk) => { if (!_loadingConfig && _config != null) { _config.ShowLegendBoxes = chk; _pnlPreview.Invalidate(); } }, "Exibe marcadores quadrados coloridos para cada série");
            _chkShowBorder = CreateCheck("🖼️ Exibir Moldura", false, 115, 96, (chk) => { if (!_loadingConfig && _config != null) { _config.ShowBorder = chk; _pnlPreview.Invalidate(); } }, "Desenha a moldura de contorno estilo formulário");
            _chkTextDividers = CreateCheck("➖ Divisores", true, 245, 96, (chk) => { if (!_loadingConfig && _config != null) { _config.TextShowDividers = chk; _pnlPreview.Invalidate(); } }, "Exibe linhas divisórias horizontais discretas");
            _chkReversed = CreateCheck("Inverter Sentido", false, 340, 96, (chk) => { if (!_loadingConfig && _config != null) { _config.IsReversed = chk; _pnlPreview.Invalidate(); } }, "Inverte a direção da linha do tempo do gráfico");

            // Linha 5: Topo e Congelar Cliques
            _chkTopMost = CreateCheck("Sempre no Topo", true, 10, 124, (chk) => { if (!_loadingConfig && _config != null) { _config.IsTopMost = chk; } }, "Mantém o widget sempre visível sobre outras janelas");
            _chkFrozen = CreateCheck("❄️ Congelar Cliques", false, 155, 124, (chk) => { if (!_loadingConfig && _config != null) { _config.IsFrozen = chk; } }, "Torna o widget transparente aos cliques do mouse");

            parent.Controls.Add(_chkShowTitle);
            parent.Controls.Add(_chkShowLabels);
            parent.Controls.Add(_chkShowValues);
            parent.Controls.Add(_chkLegendWrap);
            parent.Controls.Add(_chkShowBoxes);
            parent.Controls.Add(_chkShowBorder);
            parent.Controls.Add(_chkTextDividers);
            parent.Controls.Add(_chkReversed);
            parent.Controls.Add(_chkTopMost);
            parent.Controls.Add(_chkFrozen);
        }

        private void BuildModelTab(Panel parent, Color fg)
        {
            // Linha 1: Seleção do Modelo
            var lblStyle = new Label { Text = "Modelo:", Location = new Point(12, 12), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
            parent.Controls.Add(lblStyle);

            _cmbStyle = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(76, 9),
                Width = 368,
                Font = new Font("Segoe UI", 8.5f)
            };
            _cmbStyle.Items.Add("Curva Suave (Linhas Spline)");
            _cmbStyle.Items.Add("Área Preenchida com Gradiente");
            _cmbStyle.Items.Add("Barras no Tempo (Histograma)");
            _cmbStyle.Items.Add("Equalizador por Núcleo (VU Meter)");
            _cmbStyle.Items.Add("Linhas Digitais (Cyberpunk Step)");
            _cmbStyle.Items.Add("Pontos Luminosos (Scatter)");
            _cmbStyle.Items.Add("Radar / Spider Chart (ScottPlot 2D Polar)");
            _cmbStyle.Items.Add("Circle Progress Bar (Radial Gauge Concêntrico)");
            _cmbStyle.Items.Add("Velocímetro / Arco 180° (Half Gauge)");
            _cmbStyle.Items.Add("Donut / Rosca de Sensores");
            _cmbStyle.Items.Add("Coxcomb / Rosa Polar (Polar Area)");
            _cmbStyle.Items.Add("Barra de Progresso Linear (Horizontal Moderno)");
            _cmbStyle.Items.Add("Barras Verticais de Nível (Torres / Colunas)");
            _cmbStyle.Items.Add("Arco Esportivo 240° Cockpit (Speedometer Arc)");
            _cmbStyle.Items.Add("Mostrador Circular Completo 270°-360° com Ponteiro");
            _cmbStyle.Items.Add("Lollipop Plot (Hastes com Marcadores Luminosos)");
            _cmbStyle.Items.Add("Pizza 360° Fatiada Proporcional");
            _cmbStyle.Items.Add("Osciloscópio / Onda Simétrica de Sinal (Waveform)");
            _cmbStyle.Items.Add("Tabela de Texto (Estilo Conky Linux)");
            _cmbStyle.Items.Add("Relógio Digital & Data (com Dia da Semana)");
            _cmbStyle.Items.Add("Calendário Mensal (com Dia de Hoje Destacado)");
            _cmbStyle.Items.Add("Previsão do Tempo Multi-Dias (com Ícones e Precipitação)");
            _cmbStyle.Items.Add("Anotações & Atalhos de Teclado (Cheat Sheet)");
            _cmbStyle.Items.Add("Logo PR Performance em ASCII (Estilo Neofetch)");
            _cmbStyle.Items.Add("Relógio analógico (ponteiros)");
            _cmbStyle.Items.Add("Painel decorativo");
            _cmbStyle.Items.Add("Media Player");
            _cmbStyle.Items.Add("Barra Wave");
            _tip.SetToolTip(_cmbStyle, "Selecione o estilo visual e modelo geométrico do gráfico");
            _cmbStyle.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.GraphStyle = (HudGraphStyle)_cmbStyle.SelectedIndex;
                    _loadingConfig = true;
                    try
                    {
                        BindDimensions();
                        BindExtraModelControls();
                    }
                    finally { _loadingConfig = false; }
                    UpdateModelCustomVisibility();
                    ArrangeShortcutAppearance();
                    LayoutEffectsSection(false);
                    RefreshSensorDetails();
                    RebuildColorRows();
                    _pnlPreview.Invalidate();
                }
            };
            parent.Controls.Add(_cmbStyle);

            // Contêiner de Personalização Específica do Modelo Selecionado
            _pnlModelCustomContainer = new Panel
            {
                Location = new Point(8, 38),
                Size = new Size(444, 142),
                BackColor = Color.FromArgb(26, 26, 28)
            };
            parent.Controls.Add(_pnlModelCustomContainer);
            BuildExtraModelControls(_pnlModelCustomContainer);
            _sensorSettingsButton = new Button
            {
                Text = "Editar campos e sensores",
                Location = new Point(8, 184),
                Size = new Size(205, 25)
            };
            _sensorSettingsButton.Click += (s, e) => ToggleSensorsSection();
            parent.Controls.Add(_sensorSettingsButton);

            // 1. SUBPAINEL RADAR / SPIDER CHART
            _pnlRadarCustom = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };
            var lblRadSides = new Label { Text = "📐 Polígono:", Location = new Point(6, 12), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlRadarCustom.Controls.Add(lblRadSides);

            _cmbRadarSides = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(80, 9),
                Width = 142,
                Font = new Font("Segoe UI", 8f)
            };
            _cmbRadarSides.Items.Add("Automático (Sensores)");
            _cmbRadarSides.Items.Add("Triângulo (3 Lados)");
            _cmbRadarSides.Items.Add("Quadrado / Losango (4 Lados)");
            _cmbRadarSides.Items.Add("Pentágono (5 Lados)");
            _cmbRadarSides.Items.Add("Hexágono (6 Lados)");
            _cmbRadarSides.Items.Add("Heptágono (7 Lados)");
            _cmbRadarSides.Items.Add("Octógono (8 Lados)");
            _cmbRadarSides.Items.Add("Círculo Polar (12 Raios)");
            _tip.SetToolTip(_cmbRadarSides, "Geometria da grade do radar polar");
            _cmbRadarSides.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.RadarSides = _cmbRadarSides.SelectedIndex switch
                    {
                        1 => 3, 2 => 4, 3 => 5, 4 => 6, 5 => 7, 6 => 8, 7 => 12, _ => 0
                    };
                    _pnlPreview.Invalidate();
                }
            };
            _pnlRadarCustom.Controls.Add(_cmbRadarSides);

            var lblRadRot = new Label { Text = "🔄 Girar:", Location = new Point(230, 12), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlRadarCustom.Controls.Add(lblRadRot);

            _tbRadarRotation = new ThemedTrackBar
            {
                Location = new Point(280, 8),
                Width = 115,
                Minimum = 0,
                Maximum = 360,
                TickFrequency = 45,
                Value = 0,
                BackColor = Color.FromArgb(26, 26, 28)
            };
            _lblRadarRotVal = new Label { Text = "0°", Location = new Point(400, 12), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f) };
            _tip.SetToolTip(_tbRadarRotation, "Gire a orientação do radar polar em qualquer ângulo (0° a 360°)");
            _tbRadarRotation.Scroll += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.RadarRotationAngle = _tbRadarRotation.Value;
                    _lblRadarRotVal.Text = $"{_tbRadarRotation.Value}°";
                    _pnlPreview.Invalidate();
                }
            };
            _pnlRadarCustom.Controls.Add(_tbRadarRotation);
            _pnlRadarCustom.Controls.Add(_lblRadarRotVal);

            _chkRadarSeparateRotation = CreateCheck("Girar Séries Sobrepostas", true, 6, 44, (chk) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.RadarSeparateSeriesRotation = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Gira os polígonos de cada série/HD para que valores iguais não fiquem escondidos um atrás do outro");
            _pnlRadarCustom.Controls.Add(_chkRadarSeparateRotation);

            var lblOffset = new Label { Text = "Defasagem:", Location = new Point(218, 46), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlRadarCustom.Controls.Add(lblOffset);

            _tbRadarSeriesOffset = new ThemedTrackBar
            {
                Location = new Point(285, 42),
                Width = 110,
                Minimum = 0,
                Maximum = 90,
                TickFrequency = 15,
                Value = 15,
                BackColor = Color.FromArgb(26, 26, 28)
            };
            _lblRadarOffsetVal = new Label { Text = "15°", Location = new Point(400, 46), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f) };
            _tip.SetToolTip(_tbRadarSeriesOffset, "Ângulo de rotação entre cada série sobreposta (0° a 90°)");
            _tbRadarSeriesOffset.Scroll += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.RadarSeriesAngleOffset = _tbRadarSeriesOffset.Value;
                    _lblRadarOffsetVal.Text = $"{_tbRadarSeriesOffset.Value}°";
                    _pnlPreview.Invalidate();
                }
            };
            _pnlRadarCustom.Controls.Add(_tbRadarSeriesOffset);
            _pnlRadarCustom.Controls.Add(_lblRadarOffsetVal);
            _pnlModelCustomContainer.Controls.Add(_pnlRadarCustom);

            // 2. SUBPAINEL CIRCLE PROGRESS BAR & RADIAL GAUGES
            _pnlCircleGaugeCustom = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };
            var lblGStart = new Label { Text = "🧭 Início:", Location = new Point(6, 12), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlCircleGaugeCustom.Controls.Add(lblGStart);

            _cmbGaugeStart = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(62, 9), Width = 150, Font = new Font("Segoe UI", 8f) };
            _cmbGaugeStart.Items.AddRange(new[] { "Topo / Norte (270°)", "Direita / Leste (0°)", "Fundo / Sul (90°)", "Esquerda / Oeste (180°)" });
            _tip.SetToolTip(_cmbGaugeStart, "Posição angular onde o arco do círculo inicia");
            _cmbGaugeStart.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.GaugeStartAngle = _cmbGaugeStart.SelectedIndex switch { 1 => 0f, 2 => 90f, 3 => 180f, _ => 270f };
                    _pnlPreview.Invalidate();
                }
            };
            _pnlCircleGaugeCustom.Controls.Add(_cmbGaugeStart);

            var lblGSweep = new Label { Text = "⭕ Formato:", Location = new Point(224, 12), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlCircleGaugeCustom.Controls.Add(lblGSweep);

            _cmbGaugeSweep = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(288, 9), Width = 148, Font = new Font("Segoe UI", 8f) };
            _cmbGaugeSweep.Items.AddRange(new[] { "Círculo Completo 360°", "Três Quartos 270°", "Cockpit 240°", "Meio Círculo 180°" });
            _tip.SetToolTip(_cmbGaugeSweep, "Extensão do arco circular");
            _cmbGaugeSweep.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.GaugeSweepAngle = _cmbGaugeSweep.SelectedIndex switch { 1 => 270f, 2 => 240f, 3 => 180f, _ => 360f };
                    _pnlPreview.Invalidate();
                }
            };
            _pnlCircleGaugeCustom.Controls.Add(_cmbGaugeSweep);

            var lblGDir = new Label { Text = "🔄 Sentido:", Location = new Point(6, 46), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlCircleGaugeCustom.Controls.Add(lblGDir);

            _cmbGaugeDirection = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(62, 43), Width = 150, Font = new Font("Segoe UI", 8f) };
            _cmbGaugeDirection.Items.AddRange(new[] { "Sentido Horário ↻", "Sentido Anti-horário ↺" });
            _tip.SetToolTip(_cmbGaugeDirection, "Direção de avanço da barra circular");
            _cmbGaugeDirection.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.GaugeClockwise = (_cmbGaugeDirection.SelectedIndex == 0);
                    _pnlPreview.Invalidate();
                }
            };
            _pnlCircleGaugeCustom.Controls.Add(_cmbGaugeDirection);

            var lblGMode = new Label { Text = "📏 Modo:", Location = new Point(224, 46), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlCircleGaugeCustom.Controls.Add(lblGMode);

            _cmbGaugeMode = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(288, 43), Width = 148, Font = new Font("Segoe UI", 8f) };
            _cmbGaugeMode.Items.AddRange(new[] { "Anéis Concêntricos", "Anel Único com Média" });
            _tip.SetToolTip(_cmbGaugeMode, "Anéis múltiplos por sensor ou anel único consolidado");
            _cmbGaugeMode.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.GaugeMode = _cmbGaugeMode.SelectedIndex;
                    _pnlPreview.Invalidate();
                }
            };
            _pnlCircleGaugeCustom.Controls.Add(_cmbGaugeMode);

            var lblGSpc = new Label { Text = "Espaçamento entre Anéis:", Location = new Point(6, 80), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlCircleGaugeCustom.Controls.Add(lblGSpc);

            _cmbGaugeSpacing = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(160, 77), Width = 150, Font = new Font("Segoe UI", 8f) };
            _cmbGaugeSpacing.Items.AddRange(new[] { "Compacto (Mínimo)", "Padrão (Equilibrado)", "Espaçado (Amplo)" });
            _tip.SetToolTip(_cmbGaugeSpacing, "Distância entre os anéis concêntricos");
            _cmbGaugeSpacing.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.GaugeSpaceFraction = _cmbGaugeSpacing.SelectedIndex switch { 0 => 0.12f, 2 => 0.45f, _ => 0.25f };
                    _pnlPreview.Invalidate();
                }
            };
            _pnlCircleGaugeCustom.Controls.Add(_cmbGaugeSpacing);
            _pnlModelCustomContainer.Controls.Add(_pnlCircleGaugeCustom);

            // 3. SUBPAINEL BARRA DE PROGRESSO LINEAR
            _pnlLinearBarCustom = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };
            var lblBMode = new Label { Text = "📑 Disposição:", Location = new Point(6, 12), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlLinearBarCustom.Controls.Add(lblBMode);

            _cmbBarMode = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(88, 9), Width = 160, Font = new Font("Segoe UI", 8f) };
            _cmbBarMode.Items.AddRange(new[] { "Barras Paralelas por Sensor", "Barra Única de Média", "Empilhado (Stacked 100%)" });
            _tip.SetToolTip(_cmbBarMode, "Como as barras são dispostas na tela");
            _cmbBarMode.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.BarLayoutMode = _cmbBarMode.SelectedIndex;
                    _pnlPreview.Invalidate();
                }
            };
            _pnlLinearBarCustom.Controls.Add(_cmbBarMode);

            var lblBCorners = new Label { Text = "🔲 Cantos:", Location = new Point(258, 12), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlLinearBarCustom.Controls.Add(lblBCorners);

            _cmbBarCorners = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(318, 9), Width = 118, Font = new Font("Segoe UI", 8f) };
            _cmbBarCorners.Items.AddRange(new[] { "Arredondados", "Retos" });
            _tip.SetToolTip(_cmbBarCorners, "Estilo das bordas das barras");
            _cmbBarCorners.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.BarRoundedCorners = (_cmbBarCorners.SelectedIndex == 0);
                    _pnlPreview.Invalidate();
                }
            };
            _pnlLinearBarCustom.Controls.Add(_cmbBarCorners);

            _chkBarMarkers = CreateCheck("Marcadores de Escala (25%, 50%, 75%)", true, 6, 44, (chk) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.BarShowMarkers = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Desenha linhas de referência verticais em 25, 50 e 75%");
            _pnlLinearBarCustom.Controls.Add(_chkBarMarkers);

            _chkBarInnerValues = CreateCheck("Exibir Valores no Interior das Barras", true, 6, 74, (chk) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.BarShowInnerValues = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Mostra o percentual gravado dentro da barra preenchida");
            _pnlLinearBarCustom.Controls.Add(_chkBarInnerValues);
            _pnlModelCustomContainer.Controls.Add(_pnlLinearBarCustom);

            // 4. SUBPAINEL BARRAS VERTICAIS / COLUNAS
            _pnlVerticalBarCustom = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };
            var lblVSeg = new Label { Text = "🧱 Segmentos:", Location = new Point(6, 12), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlVerticalBarCustom.Controls.Add(lblVSeg);

            _cmbVerticalSegments = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(90, 9), Width = 145, Font = new Font("Segoe UI", 8f) };
            _cmbVerticalSegments.Items.AddRange(new[] { "Barra Sólida Contínua", "8 Blocos VU", "12 Blocos VU", "16 Blocos VU", "24 Blocos VU" });
            _tip.SetToolTip(_cmbVerticalSegments, "Dividir a barra vertical em blocos estilo equalizador/VU");
            _cmbVerticalSegments.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.BarSegments = _cmbVerticalSegments.SelectedIndex switch { 1 => 8, 2 => 12, 3 => 16, 4 => 24, _ => 0 };
                    _pnlPreview.Invalidate();
                }
            };
            _pnlVerticalBarCustom.Controls.Add(_cmbVerticalSegments);

            var lblVMode = new Label { Text = "📐 Modo:", Location = new Point(245, 12), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlVerticalBarCustom.Controls.Add(lblVMode);

            _cmbVerticalMode = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(298, 9), Width = 138, Font = new Font("Segoe UI", 8f) };
            _cmbVerticalMode.Items.AddRange(new[] { "Colunas por Sensor", "Coluna Média Única" });
            _tip.SetToolTip(_cmbVerticalMode, "Exibir uma coluna para cada sensor ou apenas uma coluna consolidada");
            _cmbVerticalMode.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.BarLayoutMode = _cmbVerticalMode.SelectedIndex;
                    _pnlPreview.Invalidate();
                }
            };
            _pnlVerticalBarCustom.Controls.Add(_cmbVerticalMode);

            _chkVerticalPeak = CreateCheck("Marcador de Pico no Topo (Peak Hold)", true, 6, 46, (chk) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.BarShowPeakHold = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Mantém uma linha no ponto mais alto atingido pela barra");
            _pnlVerticalBarCustom.Controls.Add(_chkVerticalPeak);
            _pnlModelCustomContainer.Controls.Add(_pnlVerticalBarCustom);

            // 5. SUBPAINEL GAUGES & VELOCÍMETROS
            _pnlGaugeNeedleCustom = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };
            _chkGaugeNeedle = CreateCheck("🎯 Exibir Agulha / Ponteiro com Pivô Central", true, 6, 12, (chk) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.GaugeShowNeedle = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Mostra ponteiro de velocímetro com pivô central luminoso");
            _pnlGaugeNeedleCustom.Controls.Add(_chkGaugeNeedle);

            _chkGaugeTicks = CreateCheck("📏 Exibir Graduações & Escala no Arco (0 a 100%)", true, 6, 44, (chk) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.GaugeShowTicks = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Mostra marcas radiais indicativas na borda do arco");
            _pnlGaugeNeedleCustom.Controls.Add(_chkGaugeTicks);

            var lblGAng = new Label { Text = "🧭 Formato do Arco:", Location = new Point(6, 78), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlGaugeNeedleCustom.Controls.Add(lblGAng);

            _cmbGaugeAngle = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(130, 75), Width = 180, Font = new Font("Segoe UI", 8f) };
            _cmbGaugeAngle.Items.AddRange(new[] { "180° Meio-círculo (Half Gauge)", "240° Cockpit Esportivo", "270° Mostrador Circular Amplo" });
            _tip.SetToolTip(_cmbGaugeAngle, "Geometria do mostrador do velocímetro");
            _cmbGaugeAngle.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.GaugeSweepAngle = _cmbGaugeAngle.SelectedIndex switch { 0 => 180f, 1 => 240f, _ => 270f };
                    _pnlPreview.Invalidate();
                }
            };
            _pnlGaugeNeedleCustom.Controls.Add(_cmbGaugeAngle);
            _pnlModelCustomContainer.Controls.Add(_pnlGaugeNeedleCustom);

            // 6. SUBPAINEL LOLLIPOP PLOT
            _pnlLollipopCustom = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };
            var lblLpSz = new Label { Text = "🔵 Marcador:", Location = new Point(6, 12), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlLollipopCustom.Controls.Add(lblLpSz);

            _cmbLollipopSize = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(80, 9), Width = 135, Font = new Font("Segoe UI", 8f) };
            _cmbLollipopSize.Items.AddRange(new[] { "Pequeno (4 px)", "Médio (7 px)", "Grande (10 px)" });
            _tip.SetToolTip(_cmbLollipopSize, "Diâmetro do ponto circular no topo da haste");
            _cmbLollipopSize.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.LollipopMarkerSize = _cmbLollipopSize.SelectedIndex switch { 0 => 4, 2 => 10, _ => 7 };
                    _pnlPreview.Invalidate();
                }
            };
            _pnlLollipopCustom.Controls.Add(_cmbLollipopSize);

            var lblLpOr = new Label { Text = "↕️ Orientação:", Location = new Point(228, 12), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlLollipopCustom.Controls.Add(lblLpOr);

            _cmbLollipopOrientation = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(310, 9), Width = 126, Font = new Font("Segoe UI", 8f) };
            _cmbLollipopOrientation.Items.AddRange(new[] { "Vertical (Colunas)", "Horizontal (Barras)" });
            _tip.SetToolTip(_cmbLollipopOrientation, "Direção das hastes do gráfico lollipop");
            _cmbLollipopOrientation.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.LollipopOrientation = _cmbLollipopOrientation.SelectedIndex;
                    _pnlPreview.Invalidate();
                }
            };
            _pnlLollipopCustom.Controls.Add(_cmbLollipopOrientation);

            _chkLollipopGlow = CreateCheck("✨ Aura / Brilho Neon Luminoso no Marcador", true, 6, 46, (chk) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.LollipopGlowingMarker = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Desenha um halo brilhante em volta do marcador circular");
            _pnlLollipopCustom.Controls.Add(_chkLollipopGlow);
            _pnlModelCustomContainer.Controls.Add(_pnlLollipopCustom);

            // 7. SUBPAINEL DONUT / PIE / COXCOMB
            _pnlDonutPieCustom = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };
            var lblHole = new Label { Text = "⭕ Furo Central (Donut):", Location = new Point(6, 12), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlDonutPieCustom.Controls.Add(lblHole);

            _tbDonutHole = new ThemedTrackBar { Location = new Point(148, 8), Width = 230, Minimum = 0, Maximum = 80, TickFrequency = 10, Value = 50, BackColor = Color.FromArgb(26, 26, 28) };
            _lblDonutHoleVal = new Label { Text = "50%", Location = new Point(386, 12), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f) };
            _tip.SetToolTip(_tbDonutHole, "Espessura do orifício central (0% = Pizza sem furo, 80% = Rosca fina)");
            _tbDonutHole.Scroll += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.DonutHoleFraction = _tbDonutHole.Value / 100f;
                    _lblDonutHoleVal.Text = $"{_tbDonutHole.Value}%";
                    _pnlPreview.Invalidate();
                }
            };
            _pnlDonutPieCustom.Controls.Add(_tbDonutHole);
            _pnlDonutPieCustom.Controls.Add(_lblDonutHoleVal);

            var lblPieRot = new Label { Text = "🔄 Rotação Inicial:", Location = new Point(6, 52), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlDonutPieCustom.Controls.Add(lblPieRot);

            _tbPieRotation = new ThemedTrackBar { Location = new Point(148, 48), Width = 230, Minimum = 0, Maximum = 360, TickFrequency = 45, Value = 0, BackColor = Color.FromArgb(26, 26, 28) };
            _lblPieRotationVal = new Label { Text = "0°", Location = new Point(386, 52), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f) };
            _tip.SetToolTip(_tbPieRotation, "Gire o ponto inicial das fatias circulares (0° a 360°)");
            _tbPieRotation.Scroll += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.PieRotationAngle = _tbPieRotation.Value;
                    _lblPieRotationVal.Text = $"{_tbPieRotation.Value}°";
                    _pnlPreview.Invalidate();
                }
            };
            _pnlDonutPieCustom.Controls.Add(_tbPieRotation);
            _pnlDonutPieCustom.Controls.Add(_lblPieRotationVal);
            _pnlModelCustomContainer.Controls.Add(_pnlDonutPieCustom);

            // 8. SUBPAINEL SPLINE / WAVE / VU / CARTESIANO
            _pnlSplineWaveCustom = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };
            var lblSpline = new Label { Text = "〰️ Tensão Spline:", Location = new Point(6, 12), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlSplineWaveCustom.Controls.Add(lblSpline);

            _cmbSplineTension = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(110, 9), Width = 130, Font = new Font("Segoe UI", 8f) };
            _cmbSplineTension.Items.AddRange(new[] { "Reta (0.1)", "Suave (0.35)", "Fluida (0.55)" });
            _tip.SetToolTip(_cmbSplineTension, "Nível de suavização das curvas do gráfico");
            _cmbSplineTension.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.SplineTension = _cmbSplineTension.SelectedIndex switch { 0 => 0.1f, 2 => 0.55f, _ => 0.35f };
                    _pnlPreview.Invalidate();
                }
            };
            _pnlSplineWaveCustom.Controls.Add(_cmbSplineTension);

            var lblVu = new Label { Text = "🧱 Blocos VU:", Location = new Point(252, 12), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlSplineWaveCustom.Controls.Add(lblVu);

            _cmbVuBlocks = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(328, 9), Width = 108, Font = new Font("Segoe UI", 8f) };
            _cmbVuBlocks.Items.AddRange(new[] { "8 Blocos", "12 Blocos", "16 Blocos", "24 Blocos" });
            _tip.SetToolTip(_cmbVuBlocks, "Quantidade de divisões para modos de equalizador");
            _cmbVuBlocks.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.BarSegments = _cmbVuBlocks.SelectedIndex switch { 0 => 8, 2 => 16, 3 => 24, _ => 12 };
                    _pnlPreview.Invalidate();
                }
            };
            _pnlSplineWaveCustom.Controls.Add(_cmbVuBlocks);

            _chkVertexDots = CreateCheck("✨ Exibir Marcadores Luminosos nos Vértices", false, 6, 44, (chk) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.ShowVertexDots = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Desenha pequenos pontos luminosos nos picos da curva");
            _pnlSplineWaveCustom.Controls.Add(_chkVertexDots);

            _chkFilledArea = CreateCheck("🌊 Gradiente Translúcido de Preenchimento", true, 6, 72, (chk) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.FilledArea = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Preenche a área abaixo da curva com gradiente vertical translúcido");
            _pnlSplineWaveCustom.Controls.Add(_chkFilledArea);
            _pnlModelCustomContainer.Controls.Add(_pnlSplineWaveCustom);

            // 9. SUBPAINEL TABELA DE TEXTO CONKY (LINUX STYLE)
            _pnlConkyCustom = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };

            // Linha 1: Fonte, Tamanho e Formatações (Negrito, Itálico, Sublinhado, Tachado, Auto-ajuste)
            var lblConkyFont = new Label { Text = "Fonte:", Location = new Point(6, 12), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _pnlConkyCustom.Controls.Add(lblConkyFont);

            _cmbConkyFontFamily = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(48, 9), Width = 115, Font = new Font("Segoe UI", 8.5f) };
            _cmbConkyFontFamily.AutoCompleteSource = AutoCompleteSource.ListItems;
            _cmbConkyFontFamily.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
            _cmbConkyFontFamily.Items.AddRange(GetSystemFontFamilies());
            _tip.SetToolTip(_cmbConkyFontFamily, "Família de fonte tipográfica da tabela estilo Conky (todas as fontes do Windows)");
            _cmbConkyFontFamily.SelectedIndexChanged += (s, e) =>
            {
                if (_config != null && _cmbConkyFontFamily.SelectedItem != null)
                {
                    _config.TextFontFamily = _cmbConkyFontFamily.SelectedItem.ToString() ?? "Segoe UI";
                    _pnlPreview.Invalidate();
                }
            };
            _pnlConkyCustom.Controls.Add(_cmbConkyFontFamily);

            var lblConkySize = new Label { Text = "Tam:", Location = new Point(166, 12), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlConkyCustom.Controls.Add(lblConkySize);

            _cmbConkyFontSize = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(196, 9), Width = 60, Font = new Font("Segoe UI", 8f) };
            _cmbConkyFontSize.Items.AddRange(new[] { "8 pt", "9 pt", "9.5 pt", "11 pt", "12 pt", "14 pt" });
            _tip.SetToolTip(_cmbConkyFontSize, "Tamanho da fonte do texto");
            _cmbConkyFontSize.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.TextFontSize = _cmbConkyFontSize.SelectedIndex switch { 0 => 8f, 1 => 9f, 2 => 9.5f, 3 => 11f, 4 => 12f, _ => 14f };
                    _pnlPreview.Invalidate();
                }
            };
            _pnlConkyCustom.Controls.Add(_cmbConkyFontSize);

            _chkConkyBold = CreateCheck("B", false, 258, 9, (chk) => { if (!_loadingConfig && _config != null) { _config.TextFontStyleBold = chk; _pnlPreview.Invalidate(); } }, "Negrito (Bold)");
            _chkConkyBold.Width = 32;
            _chkConkyBold.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            _pnlConkyCustom.Controls.Add(_chkConkyBold);

            _chkConkyItalic = CreateCheck("I", false, 290, 9, (chk) => { if (!_loadingConfig && _config != null) { _config.TextFontItalic = chk; _pnlPreview.Invalidate(); } }, "Itálico (Italic)");
            _chkConkyItalic.Width = 28;
            _chkConkyItalic.Font = new Font("Segoe UI", 8f, FontStyle.Italic);
            _pnlConkyCustom.Controls.Add(_chkConkyItalic);

            _chkConkyUnderline = CreateCheck("U", false, 318, 9, (chk) => { if (!_loadingConfig && _config != null) { _config.TextFontUnderline = chk; _pnlPreview.Invalidate(); } }, "Sublinhado (Underline)");
            _chkConkyUnderline.Width = 32;
            _chkConkyUnderline.Font = new Font("Segoe UI", 8f, FontStyle.Underline);
            _pnlConkyCustom.Controls.Add(_chkConkyUnderline);

            _chkConkyStrikeout = CreateCheck("S", false, 350, 9, (chk) => { if (!_loadingConfig && _config != null) { _config.TextFontStrikeout = chk; _pnlPreview.Invalidate(); } }, "Tachado (Strikeout)");
            _chkConkyStrikeout.Width = 32;
            _chkConkyStrikeout.Font = new Font("Segoe UI", 8f, FontStyle.Strikeout);
            _pnlConkyCustom.Controls.Add(_chkConkyStrikeout);

            _chkConkyAutoScale = CreateCheck("📐 Auto", false, 382, 9, (chk) => { if (!_loadingConfig && _config != null) { _config.TextAutoScaleFont = chk; _pnlPreview.Invalidate(); } }, "Auto-ajustar fonte proporcionalmente ao tamanho da caixa");
            _chkConkyAutoScale.Width = 62;
            _pnlConkyCustom.Controls.Add(_chkConkyAutoScale);

            _chkConkyUseSeriesColors = CreateCheck("🎨 Cores das Séries", true, 6, 38, (chk) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.TextUseSeriesColors = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Quando marcado, cada valor numérico usa a cor individual de sua série/sensor");
            _pnlConkyCustom.Controls.Add(_chkConkyUseSeriesColors);

            // Linha 3: Divisores, Espaçamento e Alinhamento
            _chkConkyShowDividers = CreateCheck("Linhas Divisórias (─────)", true, 6, 68, (chk) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.TextShowDividers = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Desenha linhas horizontais sutis separando seções e final da tabela");
            _chkConkyShowDividers.Width = 175;
            _pnlConkyCustom.Controls.Add(_chkConkyShowDividers);

            var lblSpacing = new Label { Text = "Espaço:", Location = new Point(188, 70), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlConkyCustom.Controls.Add(lblSpacing);

            _cmbConkyLineSpacing = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(236, 67), Width = 74, Font = new Font("Segoe UI", 8f) };
            _cmbConkyLineSpacing.Items.AddRange(new[] { "2 px", "4 px", "6 px", "8 px", "10 px" });
            _tip.SetToolTip(_cmbConkyLineSpacing, "Espaçamento vertical entre as linhas de dados");
            _cmbConkyLineSpacing.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.TextLineSpacing = _cmbConkyLineSpacing.SelectedIndex switch { 0 => 2, 1 => 4, 2 => 6, 3 => 8, _ => 10 };
                    _pnlPreview.Invalidate();
                }
            };
            _pnlConkyCustom.Controls.Add(_cmbConkyLineSpacing);

            var lblAlign = new Label { Text = "Alinh.:", Location = new Point(318, 70), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlConkyCustom.Controls.Add(lblAlign);

            _cmbConkyAlign = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(362, 67), Width = 74, Font = new Font("Segoe UI", 8f) };
            _cmbConkyAlign.Items.AddRange(new[] { "Direita", "Esquerda" });
            _tip.SetToolTip(_cmbConkyAlign, "Alinhamento dos valores na tabela (coluna à direita vs junto ao rótulo)");
            _cmbConkyAlign.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.TextValueAlign = _cmbConkyAlign.SelectedIndex;
                    _pnlPreview.Invalidate();
                }
            };
            _pnlConkyCustom.Controls.Add(_cmbConkyAlign);

            // Linha 4: Caixa Alta
            _chkConkyUpperCase = CreateCheck("🔠 Forçar Caixa Alta (MAIÚSCULO)", false, 6, 96, (chk) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.TextForceUpperCase = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Converte todos os textos, títulos e valores em letras maiúsculas");
            _chkConkyUpperCase.Width = 240;
            _pnlConkyCustom.Controls.Add(_chkConkyUpperCase);

            _pnlModelCustomContainer.Controls.Add(_pnlConkyCustom);

            // 10. SUBPAINEL RELÓGIO DIGITAL & DATA
            _pnlDateTimeCustom = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };

            // Linha 1: Formato 24h, Segundos, Empilhar Hora/Minuto e Auto-ajuste de Escala
            _chkDateTime24Hour = CreateCheck("24 Horas", true, 6, 8, (chk) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.DateTime24HourFormat = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Alterna entre formato 24h (15:24) e 12h AM/PM (03:24 PM)");
            _chkDateTime24Hour.Width = 76;
            _pnlDateTimeCustom.Controls.Add(_chkDateTime24Hour);

            _chkDateTimeSeconds = CreateCheck("Segundos", true, 84, 8, (chk) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.DateTimeShowSeconds = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Exibir os segundos no mostrador digital");
            _chkDateTimeSeconds.Width = 80;
            _pnlDateTimeCustom.Controls.Add(_chkDateTimeSeconds);

            _chkDateTimeStackHourMinute = CreateCheck("Empilhar H/M", false, 166, 8, (chk) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.DateTimeStackHourMinute = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Quebra a linha empilhando a hora sobre os minutos verticalmente");
            _chkDateTimeStackHourMinute.Width = 100;
            _pnlDateTimeCustom.Controls.Add(_chkDateTimeStackHourMinute);

            _chkDateTimeAutoScale = CreateCheck("📐 Auto-ajustar", true, 270, 8, (chk) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.DateTimeAutoScaleFont = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Aumenta ou diminui a fonte dinamicamente conforme você estica ou reduz o tamanho da caixinha");
            _chkDateTimeAutoScale.Width = 140;
            _pnlDateTimeCustom.Controls.Add(_chkDateTimeAutoScale);

            // Linha 2: Fonte, Tam, Formatações (Negrito, Itálico, Sublinhado, Tachado)
            var lblDtFont = new Label { Text = "Fonte:", Location = new Point(6, 39), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _pnlDateTimeCustom.Controls.Add(lblDtFont);

            _cmbDateTimeFontFamily = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(48, 36), Width = 115, Font = new Font("Segoe UI", 8.5f) };
            _cmbDateTimeFontFamily.AutoCompleteSource = AutoCompleteSource.ListItems;
            _cmbDateTimeFontFamily.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
            _cmbDateTimeFontFamily.Items.AddRange(GetSystemFontFamilies());
            _tip.SetToolTip(_cmbDateTimeFontFamily, "Família tipográfica da data e hora (todas as fontes instaladas no Windows)");
            _cmbDateTimeFontFamily.SelectedIndexChanged += (s, e) =>
            {
                if (_config != null && _cmbDateTimeFontFamily.SelectedItem != null)
                {
                    _config.DateTimeFontFamily = _cmbDateTimeFontFamily.SelectedItem.ToString() ?? "Segoe UI";
                    _pnlPreview.Invalidate();
                }
            };
            _pnlDateTimeCustom.Controls.Add(_cmbDateTimeFontFamily);

            var lblDtSize = new Label { Text = "Tam:", Location = new Point(166, 39), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlDateTimeCustom.Controls.Add(lblDtSize);

            _cmbDateTimeFontSize = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(198, 36), Width = 60, Font = new Font("Segoe UI", 8f) };
            _cmbDateTimeFontSize.Items.AddRange(new[] { "Auto", "14 pt", "18 pt", "22 pt", "26 pt", "32 pt", "40 pt" });
            _tip.SetToolTip(_cmbDateTimeFontSize, "Tamanho base dos dígitos do relógio");
            _cmbDateTimeFontSize.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.DateTimeFontSize = _cmbDateTimeFontSize.SelectedIndex switch
                    {
                        1 => 14f, 2 => 18f, 3 => 22f, 4 => 26f, 5 => 32f, 6 => 40f, _ => 0f
                    };
                    _pnlPreview.Invalidate();
                }
            };
            _pnlDateTimeCustom.Controls.Add(_cmbDateTimeFontSize);

            _chkDateTimeBold = CreateCheck("B", true, 262, 36, (chk) => { if (!_loadingConfig && _config != null) { _config.DateTimeFontBold = chk; _pnlPreview.Invalidate(); } }, "Negrito (Bold)");
            _chkDateTimeBold.Width = 30;
            _chkDateTimeBold.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            _pnlDateTimeCustom.Controls.Add(_chkDateTimeBold);

            _chkDateTimeItalic = CreateCheck("I", false, 294, 36, (chk) => { if (!_loadingConfig && _config != null) { _config.DateTimeFontItalic = chk; _pnlPreview.Invalidate(); } }, "Itálico (Italic)");
            _chkDateTimeItalic.Width = 26;
            _chkDateTimeItalic.Font = new Font("Segoe UI", 8f, FontStyle.Italic);
            _pnlDateTimeCustom.Controls.Add(_chkDateTimeItalic);

            _chkDateTimeUnderline = CreateCheck("U", false, 322, 36, (chk) => { if (!_loadingConfig && _config != null) { _config.DateTimeFontUnderline = chk; _pnlPreview.Invalidate(); } }, "Sublinhado (Underline)");
            _chkDateTimeUnderline.Width = 30;
            _chkDateTimeUnderline.Font = new Font("Segoe UI", 8f, FontStyle.Underline);
            _pnlDateTimeCustom.Controls.Add(_chkDateTimeUnderline);

            _chkDateTimeStrikeout = CreateCheck("S", false, 354, 36, (chk) => { if (!_loadingConfig && _config != null) { _config.DateTimeFontStrikeout = chk; _pnlPreview.Invalidate(); } }, "Tachado (Strikeout)");
            _chkDateTimeStrikeout.Width = 30;
            _chkDateTimeStrikeout.Font = new Font("Segoe UI", 8f, FontStyle.Strikeout);
            _pnlDateTimeCustom.Controls.Add(_chkDateTimeStrikeout);

            // Linha 3: Espaçamento, Alinhamento e Itens
            var lblDtSpace = new Label { Text = "Espaço:", Location = new Point(6, 69), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlDateTimeCustom.Controls.Add(lblDtSpace);

            _cmbDateTimeLineSpacing = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(52, 66), Width = 60, Font = new Font("Segoe UI", 8f) };
            _cmbDateTimeLineSpacing.Items.AddRange(new[] { "0 px", "2 px", "4 px", "6 px", "8 px", "12 px" });
            _tip.SetToolTip(_cmbDateTimeLineSpacing, "Espaçamento vertical entre as linhas de data e hora");
            _cmbDateTimeLineSpacing.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.DateTimeLineSpacing = _cmbDateTimeLineSpacing.SelectedIndex switch
                    {
                        0 => 0, 1 => 2, 2 => 4, 3 => 6, 4 => 8, _ => 12
                    };
                    _pnlPreview.Invalidate();
                }
            };
            _pnlDateTimeCustom.Controls.Add(_cmbDateTimeLineSpacing);

            var lblDtAlign = new Label { Text = "Alinh.:", Location = new Point(118, 69), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlDateTimeCustom.Controls.Add(lblDtAlign);

            _cmbDateTimeAlign = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(160, 66), Width = 72, Font = new Font("Segoe UI", 8f) };
            _cmbDateTimeAlign.Items.AddRange(new[] { "Centro", "Esquerda", "Direita" });
            _tip.SetToolTip(_cmbDateTimeAlign, "Alinhamento horizontal dos textos e dígitos");
            _cmbDateTimeAlign.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.DateTimeTextAlign = _cmbDateTimeAlign.SelectedIndex;
                    _pnlPreview.Invalidate();
                }
            };
            _pnlDateTimeCustom.Controls.Add(_cmbDateTimeAlign);

            _chkDateTimeShowTime = CreateCheck("⏰ Hora", true, 238, 66, (chk) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.DateTimeShowTime = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Exibir os dígitos do relógio");
            _chkDateTimeShowTime.Width = 64;
            _pnlDateTimeCustom.Controls.Add(_chkDateTimeShowTime);

            _chkDateTimeShowDay = CreateCheck("📅 Dia", true, 304, 66, (chk) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.DateTimeShowDayOfWeek = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Exibir o nome do dia da semana (ex: Sexta-feira)");
            _chkDateTimeShowDay.Width = 58;
            _pnlDateTimeCustom.Controls.Add(_chkDateTimeShowDay);

            _chkDateTimeShowDate = CreateCheck("📆 Data", true, 364, 66, (chk) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.DateTimeShowDate = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Exibir o dia, mês por extenso e ano");
            _chkDateTimeShowDate.Width = 66;
            _pnlDateTimeCustom.Controls.Add(_chkDateTimeShowDate);

            // Linha 4: Caixa Alta
            _chkDateTimeUpperCase = CreateCheck("🔠 Forçar Caixa Alta (MAIÚSCULO)", false, 6, 96, (chk) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.DateTimeForceUpperCase = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Exibe todos os textos da data e dia da semana em letras maiúsculas (caixa alta)");
            _chkDateTimeUpperCase.Width = 240;
            _pnlDateTimeCustom.Controls.Add(_chkDateTimeUpperCase);

            _pnlModelCustomContainer.Controls.Add(_pnlDateTimeCustom);

            // 11. SUBPAINEL CALENDÁRIO MENSAL
            _pnlCalendarCustom = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };

            _chkCalDividers = CreateCheck("Linhas Divisórias", true, 6, 12, (chk) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.TextShowDividers = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Exibir divisor horizontal sob o cabeçalho do mês");
            _pnlCalendarCustom.Controls.Add(_chkCalDividers);

            _pnlModelCustomContainer.Controls.Add(_pnlCalendarCustom);

            // 12. SUBPAINEL PREVISÃO DO TEMPO
            _pnlWeatherCustom = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };

            var lblWDays = new Label { Text = "⛅ Dias:", Location = new Point(6, 12), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _pnlWeatherCustom.Controls.Add(lblWDays);

            _cmbWeatherDays = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(56, 9), Width = 84, Font = new Font("Segoe UI", 8.5f) };
            _cmbWeatherDays.Items.AddRange(new[] { "1 Dia", "2 Dias", "3 Dias", "4 Dias", "5 Dias", "6 Dias", "7 Dias" });
            _tip.SetToolTip(_cmbWeatherDays, "Quantidade de dias na previsão do tempo");
            _cmbWeatherDays.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.WeatherDaysCount = _cmbWeatherDays.SelectedIndex + 1;
                    _pnlPreview.Invalidate();
                }
            };
            _pnlWeatherCustom.Controls.Add(_cmbWeatherDays);

            var lblWCity = new Label { Text = "📍 Cidade:", Location = new Point(148, 12), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _pnlWeatherCustom.Controls.Add(lblWCity);

            _txtWeatherCity = new TextBox { Location = new Point(208, 9), Width = 226, Font = new Font("Segoe UI", 8.5f), BackColor = Color.FromArgb(40, 40, 44), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            _tip.SetToolTip(_txtWeatherCity, "Nome da cidade (ex: São Paulo). Se vazio, detecta localização automaticamente");
            _txtWeatherCity.TextChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.WeatherCity = _txtWeatherCity.Text.Trim();
                    _pnlPreview.Invalidate();
                }
            };
            _pnlWeatherCustom.Controls.Add(_txtWeatherCity);

            _chkWeatherShowIcons = CreateCheck("Ícones Climáticos", true, 6, 46, (chk) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.WeatherShowIcons = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Exibir ilustrações vetoriais do clima (Sol, Nuvens, Chuva)");
            _chkWeatherShowIcons.Width = 125;
            _pnlWeatherCustom.Controls.Add(_chkWeatherShowIcons);

            _chkWeatherShowMinMax = CreateCheck("Temp. Mín/Máx", true, 136, 46, (chk) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.WeatherShowMinMax = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Exibir temperaturas máxima e mínima diárias");
            _chkWeatherShowMinMax.Width = 115;
            _pnlWeatherCustom.Controls.Add(_chkWeatherShowMinMax);

            _chkWeatherShowPrecip = CreateCheck("Chuva %", true, 256, 46, (chk) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.WeatherShowPrecipitation = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Exibir probabilidade de precipitação (chuva)");
            _chkWeatherShowPrecip.Width = 78;
            _pnlWeatherCustom.Controls.Add(_chkWeatherShowPrecip);

            _cmbWeatherUnit = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(340, 44), Width = 94, Font = new Font("Segoe UI", 8f) };
            _cmbWeatherUnit.Items.AddRange(new[] { "°C (Celsius)", "°F (Fahrenheit)" });
            _tip.SetToolTip(_cmbWeatherUnit, "Unidade de temperatura");
            _cmbWeatherUnit.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.WeatherUnit = _cmbWeatherUnit.SelectedIndex == 1 ? "°F" : "°C";
                    _pnlPreview.Invalidate();
                }
            };
            _pnlWeatherCustom.Controls.Add(_cmbWeatherUnit);

            _pnlModelCustomContainer.Controls.Add(_pnlWeatherCustom);

            // 13. SUBPAINEL ANOTAÇÕES & CHEAT SHEET
            _pnlNotesCustom = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };

            var lblNotesMode = new Label { Text = "Modo:", Location = new Point(6, 10), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _pnlNotesCustom.Controls.Add(lblNotesMode);

            _cmbNotesDisplayMode = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(52, 7), Width = 175, Font = new Font("Segoe UI", 8f) };
            _cmbNotesDisplayMode.Items.AddRange(new[] { "Atalhos / Teclas (2 Colunas)", "Bloco de Notas Livre", "Terminal Linux" });
            _tip.SetToolTip(_cmbNotesDisplayMode, "Selecione o formato de exibição das anotações ou atalhos");
            _cmbNotesDisplayMode.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.NotesDisplayMode = _cmbNotesDisplayMode.SelectedIndex;
                    _pnlPreview.Invalidate();
                }
            };
            _pnlNotesCustom.Controls.Add(_cmbNotesDisplayMode);

            var btnPresetHotkeys = new Button
            {
                Text = "⚡ Exemplo",
                Location = new Point(382, 6),
                Size = new Size(58, 22),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                BackColor = Color.FromArgb(48, 48, 52),
                ForeColor = Color.FromArgb(0, 230, 255)
            };
            btnPresetHotkeys.FlatAppearance.BorderSize = 1;
            btnPresetHotkeys.Click += (s, e) =>
            {
                _txtNotesContent.Text = "Win + D = Mostrar Desktop\r\nWin + L = Bloquear Windows\r\nCtrl + Shift + Esc = Taskmgr\r\nWin + E = Explorador Arquivos\r\nAlt + Tab = Alternar Janelas";
            };
            _pnlNotesCustom.Controls.Add(btnPresetHotkeys);

            _txtNotesContent = new TextBox
            {
                Location = new Point(6, 34),
                Size = new Size(432, 118),
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new Font("Consolas", 8.5f),
                BackColor = Color.FromArgb(40, 40, 44),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            _tip.SetToolTip(_txtNotesContent, "Digite seus atalhos no formato: Tecla = Descrição (uma por linha) ou texto livre");
            _txtNotesContent.TextChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.NotesRawText = _txtNotesContent.Text;
                    _pnlPreview.Invalidate();
                }
            };
            _pnlNotesCustom.Controls.Add(_txtNotesContent);

            _pnlModelCustomContainer.Controls.Add(_pnlNotesCustom);

            // 14. SUBPAINEL LOGO PR PERFORMANCE EM ARTE ASCII
            _pnlAsciiLogoCustom = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };

            var lblAsciiVar = new Label { Text = "🏷️ Estilo da Arte:", Location = new Point(6, 12), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _pnlAsciiLogoCustom.Controls.Add(lblAsciiVar);

            _cmbAsciiVariant = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(122, 9), Width = 190, Font = new Font("Segoe UI", 8.5f) };
            _cmbAsciiVariant.Items.AddRange(new[] { "Logo PR em @ (terminal)", "Bloco {PR}", "Banner compacto {PR}", "Ubuntu", "Linux Mint" });
            _tip.SetToolTip(_cmbAsciiVariant, "Estilo da logo renderizada em arte ASCII");
            _cmbAsciiVariant.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.AsciiLogoVariant = _cmbAsciiVariant.SelectedIndex;
                    RebuildColorRows();
                    _pnlPreview.Invalidate();
                }
            };
            _pnlAsciiLogoCustom.Controls.Add(_cmbAsciiVariant);

            _chkAsciiLogoHeader = CreateCheck("Exibir no Topo da Tabela Conky", false, 6, 44, (chk) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.ShowAsciiLogoHeader = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Quando marcado, desenha o logo ASCII compacto como cabeçalho no modelo Tabela Conky");
            _chkAsciiLogoHeader.Width = 260;
            _pnlAsciiLogoCustom.Controls.Add(_chkAsciiLogoHeader);

            var lblAsciiTip = new Label
            {
                Text = "💡 Dica: Para obter o visual idêntico ao Neofetch / Linux dos prints,\nutilize uma cor ciano, verde matrix ou branco neon na aba Cores.",
                Location = new Point(6, 80),
                Size = new Size(430, 40),
                ForeColor = Color.FromArgb(170, 190, 205),
                Font = new Font("Segoe UI", 8f, FontStyle.Italic)
            };
            _pnlAsciiLogoCustom.Controls.Add(lblAsciiTip);

            _pnlModelCustomContainer.Controls.Add(_pnlAsciiLogoCustom);
        }

        private void BuildDimensionsTab(Panel parent, Color fg)
        {
            _dimensionsScroll = AddEditorScroll(parent, 275);
            _pnlDimContent = _dimensionsScroll.Content;

            // 1. Tamanho do Widget (Largura x Altura)
            var lblDim = new Label
            {
                Text = "Tamanho do Widget (Largura x Altura):",
                Location = new Point(12, 10),
                Size = new Size(185, 20),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            _pnlDimContent.Controls.Add(lblDim);

            _nudWidth = new NumericUpDown { Location = new Point(205, 8), Width = 70, Minimum = 100, Maximum = 900, Value = 220 };
            _tip.SetToolTip(_nudWidth, "Largura total do widget em pixels");
            _nudWidth.ValueChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.Width = (int)_nudWidth.Value;
                    _pnlPreview.Invalidate();

                }
            };
            _pnlDimContent.Controls.Add(_nudWidth);

            var lblX = new Label { Text = "x", Location = new Point(282, 10), AutoSize = true, ForeColor = Color.White };
            _pnlDimContent.Controls.Add(lblX);

            _nudHeight = new NumericUpDown { Location = new Point(298, 8), Width = 70, Minimum = 40, Maximum = 600, Value = 85 };
            _tip.SetToolTip(_nudHeight, "Altura total do widget em pixels");
            _nudHeight.ValueChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.Height = (int)_nudHeight.Value;
                    _pnlPreview.Invalidate();

                }
            };
            _pnlDimContent.Controls.Add(_nudHeight);

            // 2. Fundo Vidro (Glass) - CheckBox e Dropdown de Efeitos (Aero Blur, Acrílico, Gradiente, etc)
            _chkGlassEffect = new ThemedCheckBox
            {
                Text = "🪟 Fundo Vidro (Glass)",
                Location = new Point(12, 42),
                Size = new Size(175, 22),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            _tip.SetToolTip(_chkGlassEffect, "Ativa efeito de composição de vidro translúcido com desfoque e contorno sutil");
            _chkGlassEffect.CheckedChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.EnableGlassEffect = _chkGlassEffect.Checked;
                    if (_chkGlassEffect.Checked && _config.GlassEffectType == 0)
                    {
                        _config.GlassEffectType = 4; // Acrílico padrão ao ativar
                        _cbGlassType.SelectedIndex = 4;
                    }
                    _cbGlassType.Enabled = _chkGlassEffect.Checked;
                    _pnlPreview.Invalidate();
                }
            };
            _pnlDimContent.Controls.Add(_chkGlassEffect);

            _cbGlassType = new ComboBox
            {
                Location = new Point(195, 40),
                Width = 185,
                Height = 24,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(28, 28, 30),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f)
            };
            _cbGlassType.Items.AddRange(new object[] {
                "0: Desativado",
                "1: Gradiente Sólido",
                "2: Gradiente Translúcido",
                "3: Aero Glass (Blur)",
                "4: Acrílico (Fluent Blur)",
                "5: Host Backdrop (Mica)",
                "6: Vidro Fosco Puro"
            });
            _tip.SetToolTip(_cbGlassType, "Escolha o estilo de efeito de vidro (Aero Blur, Acrílico Fluent, Mica ou Gradiente)");
            _cbGlassType.SelectedIndexChanged += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.GlassEffectType = _cbGlassType.SelectedIndex;
                    if (_cbGlassType.SelectedIndex > 0 && !_chkGlassEffect.Checked)
                    {
                        _chkGlassEffect.Checked = true;
                        _config.EnableGlassEffect = true;
                    }
                    else if (_cbGlassType.SelectedIndex == 0 && _chkGlassEffect.Checked)
                    {
                        _chkGlassEffect.Checked = false;
                        _config.EnableGlassEffect = false;
                    }
                    _pnlPreview.Invalidate();
                }
            };
            _pnlDimContent.Controls.Add(_cbGlassType);

            // 3. Nível de Embaçado (Blur) - TrackBar (1% a 100%)
            var lblGlassBlur = new Label
            {
                Text = "Nível de Embaçado (Blur):",
                Location = new Point(12, 74),
                Size = new Size(180, 20),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            _pnlDimContent.Controls.Add(lblGlassBlur);

            _tbGlassBlur = new ThemedTrackBar
            {
                Location = new Point(195, 72),
                Width = 185,
                Height = 22,
                AutoSize = false,
                TickStyle = TickStyle.None,
                Minimum = 1,
                Maximum = 100,
                Value = 40,
                BackColor = Color.FromArgb(32, 32, 34)
            };
            _lblGlassBlurVal = new Label { Text = "40%", Location = new Point(388, 74), Size = new Size(55, 20), ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _tip.SetToolTip(_tbGlassBlur, "Intensidade do desfoque/embaçado do vidro (1% leve a 100% fosco acrílico)");
            _tbGlassBlur.Scroll += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.GlassBlurLevel = _tbGlassBlur.Value;
                    _lblGlassBlurVal.Text = $"{_config.GlassBlurLevel}%";
                    _pnlPreview.Invalidate();
                }
            };
            _pnlDimContent.Controls.Add(_tbGlassBlur);
            _pnlDimContent.Controls.Add(_lblGlassBlurVal);

            // 4. Opacidade do Fundo / Área (0% a 100%)
            var lblOp = new Label
            {
                Text = "Opacidade do Fundo / Área:",
                Location = new Point(12, 106),
                Size = new Size(180, 20),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            _pnlDimContent.Controls.Add(lblOp);

            _tbOpacity = new ThemedTrackBar
            {
                Location = new Point(195, 104),
                Width = 185,
                Height = 22,
                AutoSize = false,
                TickStyle = TickStyle.None,
                Minimum = 0,
                Maximum = 255,
                Value = 15,
                BackColor = Color.FromArgb(32, 32, 34)
            };
            _lblOpacityVal = new Label { Text = "6%", Location = new Point(388, 106), Size = new Size(55, 20), ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _tip.SetToolTip(_tbOpacity, "Nível de transparência do preenchimento da área e do fundo (0% a 100%)");
            _tbOpacity.Scroll += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.AreaOpacity = (byte)_tbOpacity.Value;
                    _lblOpacityVal.Text = $"{(int)(_config.AreaOpacity / 255f * 100)}%";
                    _pnlPreview.Invalidate();
                }
            };
            _pnlDimContent.Controls.Add(_tbOpacity);
            _pnlDimContent.Controls.Add(_lblOpacityVal);

            // 5. Opacidade da Moldura (0% a 100%)
            var lblBorderOp = new Label
            {
                Text = "Opacidade da Moldura:",
                Location = new Point(12, 138),
                Size = new Size(180, 20),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            _pnlDimContent.Controls.Add(lblBorderOp);

            _tbBorderOpacity = new ThemedTrackBar
            {
                Location = new Point(195, 136),
                Width = 185,
                Height = 22,
                AutoSize = false,
                TickStyle = TickStyle.None,
                Minimum = 0,
                Maximum = 255,
                Value = 255,
                BackColor = Color.FromArgb(32, 32, 34)
            };
            _lblBorderOpacityVal = new Label { Text = "100%", Location = new Point(388, 138), Size = new Size(55, 20), ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _tip.SetToolTip(_tbBorderOpacity, "Nível de transparência da moldura externa do widget (0% a 100%)");
            _tbBorderOpacity.Scroll += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.BorderOpacity = (byte)_tbBorderOpacity.Value;
                    _lblBorderOpacityVal.Text = $"{(int)(_config.BorderOpacity / 255f * 100)}%";
                    _pnlPreview.Invalidate();
                }
            };
            _pnlDimContent.Controls.Add(_tbBorderOpacity);
            _pnlDimContent.Controls.Add(_lblBorderOpacityVal);

            // 6. Espessura da Moldura (1 px a 6 px)
            var lblBorderThick = new Label
            {
                Text = "Espessura da Moldura:",
                Location = new Point(12, 170),
                Size = new Size(180, 20),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            _pnlDimContent.Controls.Add(lblBorderThick);

            _tbBorderThickness = new ThemedTrackBar
            {
                Location = new Point(195, 168),
                Width = 185,
                Height = 22,
                AutoSize = false,
                TickStyle = TickStyle.None,
                Minimum = 1,
                Maximum = 6,
                Value = 1,
                BackColor = Color.FromArgb(32, 32, 34)
            };
            _lblBorderThicknessVal = new Label { Text = "1 px", Location = new Point(388, 170), Size = new Size(55, 20), ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _tip.SetToolTip(_tbBorderThickness, "Espessura da borda da moldura estilo formulário (1px a 6px)");
            _tbBorderThickness.Scroll += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.BorderThickness = _tbBorderThickness.Value;
                    _lblBorderThicknessVal.Text = $"{_config.BorderThickness} px";
                    _pnlPreview.Invalidate();
                }
            };
            _pnlDimContent.Controls.Add(_tbBorderThickness);
            _pnlDimContent.Controls.Add(_lblBorderThicknessVal);

            // 7. Espessura da Linha (1 px a 6 px)
            var lblThick = new Label
            {
                Text = "Espessura da Linha:",
                Location = new Point(12, 202),
                Size = new Size(180, 20),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            _pnlDimContent.Controls.Add(lblThick);

            _tbThickness = new ThemedTrackBar
            {
                Location = new Point(195, 200),
                Width = 185,
                Height = 22,
                AutoSize = false,
                TickStyle = TickStyle.None,
                Minimum = 1,
                Maximum = 6,
                Value = 2,
                BackColor = Color.FromArgb(32, 32, 34)
            };
            _lblThicknessVal = new Label { Text = "2 px", Location = new Point(388, 202), Size = new Size(55, 20), ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _tip.SetToolTip(_tbThickness, "Espessura dos traços e curvas do gráfico (1px a 6px)");
            _tbThickness.Scroll += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.LineThickness = _tbThickness.Value;
                    _lblThicknessVal.Text = $"{_config.LineThickness:0.#} px";
                    _pnlPreview.Invalidate();
                }
            };
            _pnlDimContent.Controls.Add(_tbThickness);
            _pnlDimContent.Controls.Add(_lblThicknessVal);

            // 8. Arredondar Bordas (0 px a 30 px)
            var lblCorner = new Label
            {
                Text = "Arredondar Bordas:",
                Location = new Point(12, 234),
                Size = new Size(180, 20),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            _pnlDimContent.Controls.Add(lblCorner);

            _tbCornerRadius = new ThemedTrackBar
            {
                Location = new Point(195, 232),
                Width = 185,
                Height = 22,
                AutoSize = false,
                TickStyle = TickStyle.None,
                Minimum = 0,
                Maximum = 30,
                Value = 0,
                BackColor = Color.FromArgb(32, 32, 34)
            };
            _lblCornerRadiusVal = new Label { Text = "0 px", Location = new Point(388, 234), Size = new Size(55, 20), ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _tip.SetToolTip(_tbCornerRadius, "Raio de arredondamento das bordas da moldura do widget (0px a 30px)");
            _tbCornerRadius.Scroll += (s, e) =>
            {
                if (!_loadingConfig && _config != null)
                {
                    _config.BorderCornerRadius = _tbCornerRadius.Value;
                    _lblCornerRadiusVal.Text = $"{_config.BorderCornerRadius} px";
                    _pnlPreview.Invalidate();
                }
            };
            _pnlDimContent.Controls.Add(_tbCornerRadius);
            _pnlDimContent.Controls.Add(_lblCornerRadiusVal);
        }

        private void DesktopHudEditorForm_Paint(object? sender, PaintEventArgs e)
        {
            // O contorno externo é responsabilidade exclusiva do MasterForm.
            // Aqui mantemos a região nula para não gerar borda/recorte interno duplicado.
            this.Region = null;
        }

        public void Cfg_Style()
        {
            PanelTheme.Apply(this);
            _iconHeader.IconColor = PanelTheme.Icon;
            StyleEditorTabs();
            Opacity = biblioteca.SystemOpacity;
        }

        #region Drag Sync With DockManager

        private void PanelTop_MouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Master.biblioteca.DockManager.Master != null)
            {
                _dragging = true;
                _dragCursor = Cursor.Position;
                _dragForm = Master.biblioteca.DockManager.Master.Location;
            }
        }

        private void PanelTop_MouseMove(object? sender, MouseEventArgs e)
        {
            if (!_dragging || Master.biblioteca.DockManager.Master == null)
                return;

            Point diff = Point.Subtract(Cursor.Position, new Size(_dragCursor));
            Master.biblioteca.DockManager.Master.Location = Point.Add(_dragForm, new Size(diff));
        }

        private void PanelTop_MouseUp(object? sender, MouseEventArgs e)
        {
            _dragging = false;
        }

        #endregion

        private CheckBox CreateCheck(string text, bool initVal, int x, int y, Action<bool> onChange, string? tooltip = null)
        {
            var chk = new ThemedCheckBox
            {
                Text = text,
                Checked = initVal,
                Location = new Point(x, y),
                AutoSize = true,
                Cursor = Cursors.Hand,
                ForeColor = Color.FromArgb(235, 235, 235),
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8.2f)
            };
            chk.CheckedChanged += (s, e) => onChange(chk.Checked);
            if (!string.IsNullOrEmpty(tooltip) && _tip != null)
                _tip.SetToolTip(chk, tooltip);
            return chk;
        }

        private void AddPaletteBtn(Control parent, string name, int width, int y, ref int x, string[] colors, string? tooltip = null)
        {
            var btn = new Button
            {
                Text = name,
                Location = new Point(x, y),
                Size = new Size(width, 24),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                BackColor = Color.FromArgb(45, 45, 48),
                ForeColor = Color.White
            };
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = Color.FromArgb(70, 70, 70);
            if (!string.IsNullOrEmpty(tooltip) && _tip != null)
                _tip.SetToolTip(btn, tooltip);

            btn.Click += (s, e) =>
            {
                if (_loadingConfig || _config == null) return;
                for (int i = 0; i < _config.Series.Count; i++)
                {
                    _config.Series[i].ColorHex = colors[i % colors.Length];
                }
                RebuildColorRows();
                _pnlPreview.Invalidate();
            };

            parent.Controls.Add(btn);
            x += width + 6;
        }

        private void DrawPreview(object? sender, PaintEventArgs e)
        {
            if (_config == null || _previewWidget == null) return;
            int width = _pnlPreview.ClientSize.Width;
            int height = _pnlPreview.ClientSize.Height;
            bool hovered = _pnlPreview.ClientRectangle.Contains(_pnlPreview.PointToClient(Cursor.Position));
            var state = e.Graphics.Save();
            try
            {
                if (_previewWidget is ShortcutBarForm shortcutPreview)
                {
                    var natural = shortcutPreview.LayoutCanvas(new Rectangle(0, 0, 1600, 1000));
                    float scale = Math.Min(1f, Math.Min((float)width / natural.Width, (float)height / natural.Height));
                    if (scale <= 0) return;
                    float left = (width - natural.Width * scale) / 2;
                    float top = (height - natural.Height * scale) / 2;
                    Point pointer = _pnlPreview.PointToClient(Cursor.Position);
                    shortcutPreview.UpdatePreviewHover(hovered
                        ? new Point((int)Math.Floor((pointer.X - left) / scale), (int)Math.Floor((pointer.Y - top) / scale))
                        : new Point(-1, -1));
                    e.Graphics.TranslateTransform(left, top);
                    e.Graphics.ScaleTransform(scale, scale);
                    width = natural.Width;
                    height = natural.Height;
                }
                else if (_desktopCard != null || _config.GraphStyle is HudGraphStyle.TextTableConky or HudGraphStyle.CalendarMonth or
                    HudGraphStyle.DateTimeAnalog or HudGraphStyle.DecorativePanel or HudGraphStyle.MediaPlayer or HudGraphStyle.AudioWave)
                {
                    int contentWidth = _desktopCard != null ? Math.Clamp(_config.Width, 115, 600) : Math.Max(32, _config.Width);
                    int contentHeight = _desktopCard != null ? Math.Clamp(_config.Height, 96, 420) : Math.Max(32, _config.Height);
                    float scale = Math.Min(1f, Math.Min((float)width / contentWidth, (float)height / contentHeight));
                    e.Graphics.TranslateTransform((width - contentWidth * scale) / 2, (height - contentHeight * scale) / 2);
                    e.Graphics.ScaleTransform(scale, scale);
                    width = contentWidth;
                    height = contentHeight;
                }
                _previewWidget.RenderPreview(e.Graphics, width, height, hovered);
            }
            finally
            {
                e.Graphics.Restore(state);
            }
        }

        private void OnSystemSnapshotReady()
        {
            if (this.IsDisposed || !this.Visible) return;
            try
            {
                if (this.InvokeRequired)
                    this.BeginInvoke(new Action(() => _pnlPreview?.Invalidate()));
                else
                    _pnlPreview?.Invalidate();
            }
            catch { }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Master.Services.Hardware.SystemInfoService.OnSnapshotReady -= OnSystemSnapshotReady;
                _previewTimer?.Dispose();
                _previewWidget?.Dispose();
                _tip?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
