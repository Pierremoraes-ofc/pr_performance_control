using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using FontAwesome.Sharp;
using Master.Models;
using Master.Services;
using Master.Services.Hardware;

namespace Master.Forms
{
    public class DesktopHudEditorForm : Form
    {
        private HudWidgetConfig? _config;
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

        private Panel _pnlPreview = null!;
        private System.Windows.Forms.Timer? _previewTimer;
        private float _previewGlowAlpha = 1.0f;
        private bool _previewGlowIncreasing = false;
        private float _previewFlickerFactor = 1.0f;
        private int _previewFlickerBurstTicks = 0;
        private int _previewNextFlickerCountdown = 120;
        private readonly Random _previewRng = new Random();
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

        private Panel _pnlTitleColorPreview = null!;
        private FlowLayoutPanel _flpSeriesColorPickers = null!;
        private Panel _pnlSeriesContainer = null!;
        private Panel _pnlSeriesTrack = null!;
        private Panel _pnlSeriesThumb = null!;
        private int _seriesScrollOffset = 0;
        private bool _isDraggingSeriesThumb = false;
        private int _dragSeriesStartY = 0;
        private int _dragStartSeriesThumbY = 0;

        private CheckBox _chkShowBorder = null!;
        private CheckBox _chkTextDividers = null!;
        private ComboBox _cmbLegendPosition = null!;
        private ComboBox _cmbTitlePosition = null!;
        private CheckBox _chkLegendWrap = null!;
        private CheckBox _chkHoverGlowEffect = null!;
        private CheckBox _chkBreathingEffect = null!;
        private ComboBox _cmbGlowTarget = null!;
        private CheckBox _chkBadContactEffect = null!;
        private ComboBox _cmbGlowSpeed = null!;

        private Panel _pnlBorderColorPreview = null!;
        private Panel _pnlDividerColorPreview = null!;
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
        private Panel _pnlConkyLabelColorPreview = null!;
        private Panel _pnlConkyValueColorPreview = null!;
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
        private Panel _pnlCalTodayColorPreview = null!;
        private Panel _pnlCalWeekendColorPreview = null!;
        private CheckBox _chkCalHighlightWeekend = null!;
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
        private Panel _pnlNotesLeftColorPreview = null!;
        private Panel _pnlNotesRightColorPreview = null!;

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

        public void LoadConfig(HudWidgetConfig config, Action onSaved)
        {
            _config = config;
            _onSaved = onSaved;

            _lblInfo.Text = _config.Title.ToUpperInvariant();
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
            _chkHoverGlowEffect.Checked = _config.EnableHoverGlowEffect;
            _chkBreathingEffect.Checked = _config.EnableBreathingEffect;
            _chkBadContactEffect.Checked = _config.EnableBadContactEffect;
            _cmbGlowSpeed.SelectedIndex = Math.Clamp(_config.GlowSpeed - 1, 0, 4);
            _cmbGlowTarget.SelectedIndex = Math.Clamp(_config.GlowEffectTarget, 0, 2);
            _cmbLegendPosition.SelectedIndex = Math.Clamp(_config.LegendPosition, 0, 3);
            _cmbTitlePosition.SelectedIndex = Math.Clamp(_config.TitlePosition, 0, 8);
            _chkLegendWrap.Checked = _config.LegendWrap;

            _nudWidth.Value = Math.Clamp(_config.Width, _nudWidth.Minimum, _nudWidth.Maximum);
            _nudHeight.Value = Math.Clamp(_config.Height, _nudHeight.Minimum, _nudHeight.Maximum);

            _tbThickness.Value = Math.Clamp((int)Math.Round(_config.LineThickness), _tbThickness.Minimum, _tbThickness.Maximum);
            _lblThicknessVal.Text = $"{_config.LineThickness:0.#} px";

            _tbBorderThickness.Value = Math.Clamp(_config.BorderThickness, _tbBorderThickness.Minimum, _tbBorderThickness.Maximum);
            _lblBorderThicknessVal.Text = $"{_config.BorderThickness} px";

            _tbBorderOpacity.Value = Math.Clamp((int)_config.BorderOpacity, _tbBorderOpacity.Minimum, _tbBorderOpacity.Maximum);
            _lblBorderOpacityVal.Text = $"{(int)(_config.BorderOpacity / 255f * 100)}%";

            _tbOpacity.Value = Math.Clamp((int)_config.AreaOpacity, _tbOpacity.Minimum, _tbOpacity.Maximum);
            _lblOpacityVal.Text = $"{(int)(_config.AreaOpacity / 255f * 100)}%";

            _pnlTitleColorPreview.BackColor = _config.GetTitleColor();
            _pnlBorderColorPreview.BackColor = _config.GetBorderColor();
            _pnlDividerColorPreview.BackColor = _config.GetDividerColor();
            RebuildSeriesColorPickers();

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
            try { _pnlConkyLabelColorPreview.BackColor = ColorTranslator.FromHtml(_config.TextLabelColorHex); } catch { }
            try { _pnlConkyValueColorPreview.BackColor = ColorTranslator.FromHtml(_config.TextValueColorHex); } catch { }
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
            _pnlCalTodayColorPreview.BackColor = _config.GetCalendarTodayColor();
            _pnlCalWeekendColorPreview.BackColor = _config.GetCalendarWeekendColor();
            _chkCalHighlightWeekend.Checked = !string.IsNullOrWhiteSpace(_config.CalendarWeekendColorHex);
            _chkCalDividers.Checked = _config.TextShowDividers;

            // 12. Previsão do Tempo
            _cmbWeatherDays.SelectedIndex = Math.Clamp(_config.WeatherDaysCount - 1, 0, 6);
            _txtWeatherCity.Text = _config.WeatherCity ?? "";
            _chkWeatherShowIcons.Checked = _config.WeatherShowIcons;
            _chkWeatherShowMinMax.Checked = _config.WeatherShowMinMax;
            _chkWeatherShowPrecip.Checked = _config.WeatherShowPrecipitation;
            _cmbWeatherUnit.SelectedIndex = string.Equals(_config.WeatherUnit, "°F", StringComparison.OrdinalIgnoreCase) ? 1 : 0;

            // 13. Anotações & Teclas de Atalho (Cheat Sheet)
            _cmbNotesDisplayMode.SelectedIndex = Math.Clamp(_config.NotesDisplayMode, 0, 1);
            _txtNotesContent.Text = _config.NotesRawText ?? "";
            _pnlNotesLeftColorPreview.BackColor = _config.GetNotesLeftColor();
            _pnlNotesRightColorPreview.BackColor = _config.GetNotesRightColor();

            // 14. Logo PR Performance em ASCII
            _cmbAsciiVariant.SelectedIndex = Math.Clamp(_config.AsciiLogoVariant, 0, 2);
            _chkAsciiLogoHeader.Checked = _config.ShowAsciiLogoHeader;

            UpdateModelCustomVisibility();

            SwitchTab(0);
            _pnlPreview.Invalidate();
        }

        private void UpdateModelCustomVisibility()
        {
            if (_config == null) return;

            if (_pnlRadarCustom != null) _pnlRadarCustom.Visible = (_config.GraphStyle == HudGraphStyle.RadarSpider);
            if (_pnlCircleGaugeCustom != null) _pnlCircleGaugeCustom.Visible = (_config.GraphStyle == HudGraphStyle.CircleProgress);
            if (_pnlLinearBarCustom != null) _pnlLinearBarCustom.Visible = (_config.GraphStyle == HudGraphStyle.LinearProgressBar);
            if (_pnlVerticalBarCustom != null) _pnlVerticalBarCustom.Visible = (_config.GraphStyle == HudGraphStyle.VerticalProgressBar);
            if (_pnlGaugeNeedleCustom != null) _pnlGaugeNeedleCustom.Visible = (_config.GraphStyle is HudGraphStyle.HalfGauge or HudGraphStyle.ArcGauge240 or HudGraphStyle.FullCircularGauge);
            if (_pnlLollipopCustom != null) _pnlLollipopCustom.Visible = (_config.GraphStyle == HudGraphStyle.Lollipop);
            if (_pnlDonutPieCustom != null) _pnlDonutPieCustom.Visible = (_config.GraphStyle is HudGraphStyle.DonutChart or HudGraphStyle.PieChart or HudGraphStyle.Coxcomb);
            if (_pnlSplineWaveCustom != null) _pnlSplineWaveCustom.Visible = (_config.GraphStyle is HudGraphStyle.SmoothLine or HudGraphStyle.AreaGradient or HudGraphStyle.Waveform or HudGraphStyle.DigitalStep or HudGraphStyle.Dots or HudGraphStyle.Bars or HudGraphStyle.Equalizer);
            if (_pnlConkyCustom != null) _pnlConkyCustom.Visible = (_config.GraphStyle == HudGraphStyle.TextTableConky);
            if (_pnlDateTimeCustom != null) _pnlDateTimeCustom.Visible = (_config.GraphStyle == HudGraphStyle.DateTimeDigital);
            if (_pnlCalendarCustom != null) _pnlCalendarCustom.Visible = (_config.GraphStyle == HudGraphStyle.CalendarMonth);
            if (_pnlWeatherCustom != null) _pnlWeatherCustom.Visible = (_config.GraphStyle == HudGraphStyle.WeatherForecast);
            if (_pnlNotesCustom != null) _pnlNotesCustom.Visible = (_config.GraphStyle == HudGraphStyle.NotesCheatSheet);
            if (_pnlAsciiLogoCustom != null) _pnlAsciiLogoCustom.Visible = (_config.GraphStyle == HudGraphStyle.AsciiLogoNeofetch);
        }

        private void RebuildSeriesColorPickers()
        {
            if (_config == null) return;
            _flpSeriesColorPickers.Controls.Clear();

            for (int i = 0; i < _config.Series.Count; i++)
            {
                int sIdx = i;
                var sCfg = _config.Series[sIdx];
                string compactName = DesktopHudWidgetForm.GetCompactSeriesLabel(sCfg.Label, sCfg.SensorId);

                var btnColor = new Button
                {
                    Text = compactName,
                    Size = new Size(58, 26),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = sCfg.GetColor(),
                    ForeColor = (sCfg.GetColor().R * 0.299 + sCfg.GetColor().G * 0.587 + sCfg.GetColor().B * 0.114) > 140 ? Color.Black : Color.White,
                    Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                    Cursor = Cursors.Hand,
                    Margin = new Padding(2, 2, 4, 2)
                };
                btnColor.FlatAppearance.BorderSize = 1;
                btnColor.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 80);
                btnColor.MouseWheel += OnSeriesMouseWheel;
                if (_tip != null)
                    _tip.SetToolTip(btnColor, $"Clique para personalizar a cor individual de {compactName}");

                btnColor.Click += (s, e) =>
                {
                    using var cd = new ColorDialog
                    {
                        Color = sCfg.GetColor(),
                        FullOpen = true
                    };
                    if (cd.ShowDialog() == DialogResult.OK)
                    {
                        sCfg.ColorHex = $"#{cd.Color.R:X2}{cd.Color.G:X2}{cd.Color.B:X2}";
                        btnColor.BackColor = cd.Color;
                        btnColor.ForeColor = (cd.Color.R * 0.299 + cd.Color.G * 0.587 + cd.Color.B * 0.114) > 140 ? Color.Black : Color.White;
                        _pnlPreview.Invalidate();
                    }
                };
                _flpSeriesColorPickers.Controls.Add(btnColor);
            }

            _flpSeriesColorPickers.PerformLayout();
            UpdateSeriesScrollbarPosition();
        }

        private void SwitchTab(int tabIndex)
        {
            Color activeBg = Color.FromArgb(0, 110, 55);
            Color inactiveBg = Color.FromArgb(45, 45, 48);

            _btnTabDisplay.BackColor = tabIndex == 0 ? activeBg : inactiveBg;
            _btnTabModel.BackColor = tabIndex == 1 ? activeBg : inactiveBg;
            _btnTabColors.BackColor = tabIndex == 2 ? activeBg : inactiveBg;
            _btnTabDimensions.BackColor = tabIndex == 3 ? activeBg : inactiveBg;

            _pnlTabDisplay.Visible = (tabIndex == 0);
            _pnlTabModel.Visible = (tabIndex == 1);
            _pnlTabColors.Visible = (tabIndex == 2);
            _pnlTabDimensions.Visible = (tabIndex == 3);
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
            grpPreview.Controls.Add(_pnlPreview);
            this.Controls.Add(grpPreview);

            _previewTimer = new System.Windows.Forms.Timer { Interval = 30 };
            _previewTimer.Tick += (s, e) =>
            {
                if (_config != null && (_config.EnableBreathingEffect || _config.EnableHoverGlowEffect || _config.EnableBadContactEffect))
                {
                    float speedMultiplier = _config.GlowSpeed switch
                    {
                        1 => 0.5f,
                        2 => 0.75f,
                        3 => 1.0f,
                        4 => 1.6f,
                        5 => 2.5f,
                        _ => 1.0f
                    };

                    if (_config.EnableBadContactEffect)
                    {
                        if (_previewFlickerBurstTicks > 0)
                        {
                            _previewFlickerBurstTicks--;
                            int r = _previewRng.Next(0, 10);
                            if (r < 3) _previewFlickerFactor = 0.05f;
                            else if (r < 6) _previewFlickerFactor = 0.30f;
                            else if (r < 8) _previewFlickerFactor = 1.25f;
                            else _previewFlickerFactor = 0.85f;

                            if (_previewFlickerBurstTicks == 0)
                            {
                                _previewFlickerFactor = 1.0f;
                                _previewNextFlickerCountdown = _previewRng.Next(160, 450); // Feedback rápido no preview
                            }
                        }
                        else
                        {
                            _previewNextFlickerCountdown--;
                            if (_previewNextFlickerCountdown <= 0)
                            {
                                _previewFlickerBurstTicks = _previewRng.Next(10, 20);
                                _previewFlickerFactor = 0.10f;
                            }
                        }
                    }
                    else
                    {
                        _previewFlickerFactor = 1.0f;
                    }

                    if (_previewGlowIncreasing)
                    {
                        _previewGlowAlpha += 0.035f * speedMultiplier;
                        if (_previewGlowAlpha >= 1.0f)
                        {
                            _previewGlowAlpha = 1.0f;
                            _previewGlowIncreasing = false;
                        }
                    }
                    else
                    {
                        _previewGlowAlpha -= 0.035f * speedMultiplier;
                        if (_previewGlowAlpha <= 0.35f)
                        {
                            _previewGlowAlpha = 0.35f;
                            _previewGlowIncreasing = true;
                        }
                    }
                }
                else
                {
                    _previewGlowAlpha = 1.0f;
                    _previewFlickerFactor = 1.0f;
                }
                _pnlPreview.Invalidate();
            };
            _previewTimer.Start();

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
            BuildDisplayTab(_pnlTabDisplay, fg);
            _pnlTabContainer.Controls.Add(_pnlTabDisplay);

            // ABA 1: MODELO & PERSONALIZAÇÃO AVANÇADA
            _pnlTabModel = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(32, 32, 34), Visible = false };
            BuildModelTab(_pnlTabModel, fg);
            _pnlTabContainer.Controls.Add(_pnlTabModel);

            // ABA 2: CORES & PALETAS
            _pnlTabColors = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(32, 32, 34), Visible = false };
            BuildColorsTab(_pnlTabColors, fg);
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
            btnSave.FlatAppearance.BorderSize = 1;
            btnSave.FlatAppearance.BorderColor = Master.biblioteca.borderColor;
            _tip.SetToolTip(btnSave, "Salva as configurações e atualiza os widgets no desktop");
            btnSave.Click += (s, e) =>
            {
                if (_config != null)
                {
                    JsonConfigService.SaveSettings();
                    DesktopHudManager.RefreshWidget(_config.Id);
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
            _txtTitle.TextChanged += (s, e) => { if (_config != null) { _config.Title = _txtTitle.Text; _lblInfo.Text = _config.Title.ToUpperInvariant(); _pnlPreview.Invalidate(); } };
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
                if (_config != null)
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
                if (_config != null)
                {
                    _config.TitlePosition = _cmbTitlePosition.SelectedIndex;
                    _pnlPreview.Invalidate();
                }
            };
            parent.Controls.Add(_cmbTitlePosition);

            // Linha 3: Checkboxes Principais de Informações e Quebra de Linha
            _chkShowTitle = CreateCheck("Exibir Título", true, 10, 68, (chk) => { if (_config != null) { _config.ShowTitle = chk; _pnlPreview.Invalidate(); } }, "Exibe ou oculta o título no widget");
            _chkShowLabels = CreateCheck("Exibir Rótulos", true, 115, 68, (chk) => { if (_config != null) { _config.ShowLabels = chk; _pnlPreview.Invalidate(); } }, "Exibe os nomes de cada sensor (ex: C:, GPU)");
            _chkShowValues = CreateCheck("Exibir Valores %", true, 220, 68, (chk) => { if (_config != null) { _config.ShowValues = chk; _pnlPreview.Invalidate(); } }, "Exibe valores percentuais em tempo real");
            _chkLegendWrap = CreateCheck("Quebra Auto", true, 340, 68, (chk) => { if (_config != null) { _config.LegendWrap = chk; _pnlPreview.Invalidate(); } }, "Quebra legendas para nova linha ao invés de cortar");

            // Linha 4: Caixinhas, Moldura e Linhas Divisórias
            _chkShowBoxes = CreateCheck("Caixinhas (■)", true, 10, 96, (chk) => { if (_config != null) { _config.ShowLegendBoxes = chk; _pnlPreview.Invalidate(); } }, "Exibe marcadores quadrados coloridos para cada série");
            _chkShowBorder = CreateCheck("🖼️ Exibir Moldura", false, 115, 96, (chk) => { if (_config != null) { _config.ShowBorder = chk; _pnlPreview.Invalidate(); } }, "Desenha a moldura de contorno estilo formulário");
            _chkTextDividers = CreateCheck("➖ Divisores", true, 245, 96, (chk) => { if (_config != null) { _config.TextShowDividers = chk; _pnlPreview.Invalidate(); } }, "Exibe linhas divisórias horizontais discretas");
            _chkReversed = CreateCheck("Inverter Sentido", false, 340, 96, (chk) => { if (_config != null) { _config.IsReversed = chk; _pnlPreview.Invalidate(); } }, "Inverte a direção da linha do tempo do gráfico");

            // Linha 5: Topo e Congelar Cliques
            _chkTopMost = CreateCheck("Sempre no Topo", true, 10, 124, (chk) => { if (_config != null) { _config.IsTopMost = chk; } }, "Mantém o widget sempre visível sobre outras janelas");
            _chkFrozen = CreateCheck("❄️ Congelar Cliques", false, 155, 124, (chk) => { if (_config != null) { _config.IsFrozen = chk; } }, "Torna o widget transparente aos cliques do mouse");

            // Linha 6: Brilho ao Passar Mouse e Respiração Pulsante
            _chkHoverGlowEffect = CreateCheck("✨ Brilho Hover", false, 10, 150, (chk) => { if (_config != null) { _config.EnableHoverGlowEffect = chk; _pnlPreview.Invalidate(); } }, "Ao passar o cursor do mouse sobre o widget, ele brilha e apaga suavemente");
            _chkBreathingEffect = CreateCheck("💫 Respiração Pulsante", false, 140, 150, (chk) => { if (_config != null) { _config.EnableBreathingEffect = chk; _pnlPreview.Invalidate(); } }, "Efeito contínuo de brilho pulsante no desktop");

            var lblGlowTarget = new Label { Text = "Alvo:", Location = new Point(285, 153), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _cmbGlowTarget = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(320, 149),
                Width = 124,
                Font = new Font("Segoe UI", 8f)
            };
            _cmbGlowTarget.Items.AddRange(new[] { "Ambos (Caixa e Texto)", "Apenas Caixa / Borda", "Apenas Textos" });
            _tip.SetToolTip(_cmbGlowTarget, "Define onde aplicar os efeitos visuais de brilho e respiração");
            _cmbGlowTarget.SelectedIndexChanged += (s, e) =>
            {
                if (_config != null)
                {
                    _config.GlowEffectTarget = _cmbGlowTarget.SelectedIndex;
                    _pnlPreview.Invalidate();
                }
            };
            parent.Controls.Add(lblGlowTarget);
            parent.Controls.Add(_cmbGlowTarget);

            // Linha 7: Efeito Mau Contato e Velocidade do Brilho
            _chkBadContactEffect = CreateCheck("⚡ Mau Contato", false, 10, 178, (chk) => { if (_config != null) { _config.EnableBadContactEffect = chk; _pnlPreview.Invalidate(); } }, "Piscadas erráticas aleatórias simulando lâmpada fluorescente / mau contato elétrico");
            _chkBadContactEffect.Width = 145;

            var lblGlowSpeed = new Label { Text = "Velocidade:", Location = new Point(165, 180), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _cmbGlowSpeed = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(238, 176),
                Width = 206,
                Font = new Font("Segoe UI", 8f)
            };
            _cmbGlowSpeed.Items.AddRange(new[] { "Muito Lento (0.5x)", "Lento (0.75x)", "Normal (1.0x)", "Rápido (1.6x)", "Turbo (2.5x)" });
            _tip.SetToolTip(_cmbGlowSpeed, "Ajuste a velocidade de pulso, respiração e oscilações dos efeitos visuais");
            _cmbGlowSpeed.SelectedIndexChanged += (s, e) =>
            {
                if (_config != null)
                {
                    _config.GlowSpeed = _cmbGlowSpeed.SelectedIndex + 1;
                    _pnlPreview.Invalidate();
                }
            };

            parent.Controls.Add(_chkBadContactEffect);
            parent.Controls.Add(lblGlowSpeed);
            parent.Controls.Add(_cmbGlowSpeed);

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
            parent.Controls.Add(_chkHoverGlowEffect);
            parent.Controls.Add(_chkBreathingEffect);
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
            _tip.SetToolTip(_cmbStyle, "Selecione o estilo visual e modelo geométrico do gráfico");
            _cmbStyle.SelectedIndexChanged += (s, e) =>
            {
                if (_config != null)
                {
                    _config.GraphStyle = (HudGraphStyle)_cmbStyle.SelectedIndex;
                    UpdateModelCustomVisibility();
                    _pnlPreview.Invalidate();
                }
            };
            parent.Controls.Add(_cmbStyle);

            // Contêiner de Personalização Específica do Modelo Selecionado
            _pnlModelCustomContainer = new Panel
            {
                Location = new Point(8, 38),
                Size = new Size(444, 158),
                BackColor = Color.FromArgb(26, 26, 28)
            };
            parent.Controls.Add(_pnlModelCustomContainer);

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
                if (_config != null)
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

            _tbRadarRotation = new TrackBar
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
                if (_config != null)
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
                if (_config != null)
                {
                    _config.RadarSeparateSeriesRotation = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Gira os polígonos de cada série/HD para que valores iguais não fiquem escondidos um atrás do outro");
            _pnlRadarCustom.Controls.Add(_chkRadarSeparateRotation);

            var lblOffset = new Label { Text = "Defasagem:", Location = new Point(218, 46), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlRadarCustom.Controls.Add(lblOffset);

            _tbRadarSeriesOffset = new TrackBar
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
                if (_config != null)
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
                if (_config != null)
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
                if (_config != null)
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
                if (_config != null)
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
                if (_config != null)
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
                if (_config != null)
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
                if (_config != null)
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
                if (_config != null)
                {
                    _config.BarRoundedCorners = (_cmbBarCorners.SelectedIndex == 0);
                    _pnlPreview.Invalidate();
                }
            };
            _pnlLinearBarCustom.Controls.Add(_cmbBarCorners);

            _chkBarMarkers = CreateCheck("Marcadores de Escala (25%, 50%, 75%)", true, 6, 44, (chk) =>
            {
                if (_config != null)
                {
                    _config.BarShowMarkers = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Desenha linhas de referência verticais em 25, 50 e 75%");
            _pnlLinearBarCustom.Controls.Add(_chkBarMarkers);

            _chkBarInnerValues = CreateCheck("Exibir Valores no Interior das Barras", true, 6, 74, (chk) =>
            {
                if (_config != null)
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
                if (_config != null)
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
                if (_config != null)
                {
                    _config.BarLayoutMode = _cmbVerticalMode.SelectedIndex;
                    _pnlPreview.Invalidate();
                }
            };
            _pnlVerticalBarCustom.Controls.Add(_cmbVerticalMode);

            _chkVerticalPeak = CreateCheck("Marcador de Pico no Topo (Peak Hold)", true, 6, 46, (chk) =>
            {
                if (_config != null)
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
                if (_config != null)
                {
                    _config.GaugeShowNeedle = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Mostra ponteiro de velocímetro com pivô central luminoso");
            _pnlGaugeNeedleCustom.Controls.Add(_chkGaugeNeedle);

            _chkGaugeTicks = CreateCheck("📏 Exibir Graduações & Escala no Arco (0 a 100%)", true, 6, 44, (chk) =>
            {
                if (_config != null)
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
                if (_config != null)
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
                if (_config != null)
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
                if (_config != null)
                {
                    _config.LollipopOrientation = _cmbLollipopOrientation.SelectedIndex;
                    _pnlPreview.Invalidate();
                }
            };
            _pnlLollipopCustom.Controls.Add(_cmbLollipopOrientation);

            _chkLollipopGlow = CreateCheck("✨ Aura / Brilho Neon Luminoso no Marcador", true, 6, 46, (chk) =>
            {
                if (_config != null)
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

            _tbDonutHole = new TrackBar { Location = new Point(148, 8), Width = 230, Minimum = 0, Maximum = 80, TickFrequency = 10, Value = 50, BackColor = Color.FromArgb(26, 26, 28) };
            _lblDonutHoleVal = new Label { Text = "50%", Location = new Point(386, 12), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f) };
            _tip.SetToolTip(_tbDonutHole, "Espessura do orifício central (0% = Pizza sem furo, 80% = Rosca fina)");
            _tbDonutHole.Scroll += (s, e) =>
            {
                if (_config != null)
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

            _tbPieRotation = new TrackBar { Location = new Point(148, 48), Width = 230, Minimum = 0, Maximum = 360, TickFrequency = 45, Value = 0, BackColor = Color.FromArgb(26, 26, 28) };
            _lblPieRotationVal = new Label { Text = "0°", Location = new Point(386, 52), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f) };
            _tip.SetToolTip(_tbPieRotation, "Gire o ponto inicial das fatias circulares (0° a 360°)");
            _tbPieRotation.Scroll += (s, e) =>
            {
                if (_config != null)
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
                if (_config != null)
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
                if (_config != null)
                {
                    _config.BarSegments = _cmbVuBlocks.SelectedIndex switch { 0 => 8, 2 => 16, 3 => 24, _ => 12 };
                    _pnlPreview.Invalidate();
                }
            };
            _pnlSplineWaveCustom.Controls.Add(_cmbVuBlocks);

            _chkVertexDots = CreateCheck("✨ Exibir Marcadores Luminosos nos Vértices", false, 6, 44, (chk) =>
            {
                if (_config != null)
                {
                    _config.ShowVertexDots = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Desenha pequenos pontos luminosos nos picos da curva");
            _pnlSplineWaveCustom.Controls.Add(_chkVertexDots);

            _chkFilledArea = CreateCheck("🌊 Gradiente Translúcido de Preenchimento", true, 6, 72, (chk) =>
            {
                if (_config != null)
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
                if (_config != null)
                {
                    _config.TextFontSize = _cmbConkyFontSize.SelectedIndex switch { 0 => 8f, 1 => 9f, 2 => 9.5f, 3 => 11f, 4 => 12f, _ => 14f };
                    _pnlPreview.Invalidate();
                }
            };
            _pnlConkyCustom.Controls.Add(_cmbConkyFontSize);

            _chkConkyBold = CreateCheck("B", false, 258, 9, (chk) => { if (_config != null) { _config.TextFontStyleBold = chk; _pnlPreview.Invalidate(); } }, "Negrito (Bold)");
            _chkConkyBold.Width = 32;
            _chkConkyBold.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            _pnlConkyCustom.Controls.Add(_chkConkyBold);

            _chkConkyItalic = CreateCheck("I", false, 290, 9, (chk) => { if (_config != null) { _config.TextFontItalic = chk; _pnlPreview.Invalidate(); } }, "Itálico (Italic)");
            _chkConkyItalic.Width = 28;
            _chkConkyItalic.Font = new Font("Segoe UI", 8f, FontStyle.Italic);
            _pnlConkyCustom.Controls.Add(_chkConkyItalic);

            _chkConkyUnderline = CreateCheck("U", false, 318, 9, (chk) => { if (_config != null) { _config.TextFontUnderline = chk; _pnlPreview.Invalidate(); } }, "Sublinhado (Underline)");
            _chkConkyUnderline.Width = 32;
            _chkConkyUnderline.Font = new Font("Segoe UI", 8f, FontStyle.Underline);
            _pnlConkyCustom.Controls.Add(_chkConkyUnderline);

            _chkConkyStrikeout = CreateCheck("S", false, 350, 9, (chk) => { if (_config != null) { _config.TextFontStrikeout = chk; _pnlPreview.Invalidate(); } }, "Tachado (Strikeout)");
            _chkConkyStrikeout.Width = 32;
            _chkConkyStrikeout.Font = new Font("Segoe UI", 8f, FontStyle.Strikeout);
            _pnlConkyCustom.Controls.Add(_chkConkyStrikeout);

            _chkConkyAutoScale = CreateCheck("📐 Auto", false, 382, 9, (chk) => { if (_config != null) { _config.TextAutoScaleFont = chk; _pnlPreview.Invalidate(); } }, "Auto-ajustar fonte proporcionalmente ao tamanho da caixa");
            _chkConkyAutoScale.Width = 62;
            _pnlConkyCustom.Controls.Add(_chkConkyAutoScale);

            // Linha 2: Cor do Rótulo e Cor do Valor
            var lblColLabel = new Label { Text = "🏷️ Cor Rótulos:", Location = new Point(6, 40), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlConkyCustom.Controls.Add(lblColLabel);

            _pnlConkyLabelColorPreview = new Panel
            {
                Location = new Point(94, 38),
                Size = new Size(24, 20),
                BackColor = Color.FromArgb(128, 216, 255),
                BorderStyle = BorderStyle.FixedSingle,
                Cursor = Cursors.Hand
            };
            _tip.SetToolTip(_pnlConkyLabelColorPreview, "Clique para alterar a cor dos nomes/sensores à esquerda");
            _pnlConkyLabelColorPreview.Click += (s, e) =>
            {
                using var cd = new ColorDialog { Color = _pnlConkyLabelColorPreview.BackColor };
                if (cd.ShowDialog() == DialogResult.OK && _config != null)
                {
                    _pnlConkyLabelColorPreview.BackColor = cd.Color;
                    _config.TextLabelColorHex = $"#{cd.Color.R:X2}{cd.Color.G:X2}{cd.Color.B:X2}";
                    _pnlPreview.Invalidate();
                }
            };
            _pnlConkyCustom.Controls.Add(_pnlConkyLabelColorPreview);

            var lblColVal = new Label { Text = "📊 Cor Valores:", Location = new Point(132, 40), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlConkyCustom.Controls.Add(lblColVal);

            _pnlConkyValueColorPreview = new Panel
            {
                Location = new Point(220, 38),
                Size = new Size(24, 20),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Cursor = Cursors.Hand
            };
            _tip.SetToolTip(_pnlConkyValueColorPreview, "Clique para alterar a cor padrão dos valores à direita");
            _pnlConkyValueColorPreview.Click += (s, e) =>
            {
                using var cd = new ColorDialog { Color = _pnlConkyValueColorPreview.BackColor };
                if (cd.ShowDialog() == DialogResult.OK && _config != null)
                {
                    _pnlConkyValueColorPreview.BackColor = cd.Color;
                    _config.TextValueColorHex = $"#{cd.Color.R:X2}{cd.Color.G:X2}{cd.Color.B:X2}";
                    _pnlPreview.Invalidate();
                }
            };
            _pnlConkyCustom.Controls.Add(_pnlConkyValueColorPreview);

            _chkConkyUseSeriesColors = CreateCheck("🎨 Cores das Séries", true, 256, 38, (chk) =>
            {
                if (_config != null)
                {
                    _config.TextUseSeriesColors = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Quando marcado, cada valor numérico usa a cor individual de sua série/sensor");
            _pnlConkyCustom.Controls.Add(_chkConkyUseSeriesColors);

            // Linha 3: Divisores, Espaçamento e Alinhamento
            _chkConkyShowDividers = CreateCheck("Linhas Divisórias (─────)", true, 6, 68, (chk) =>
            {
                if (_config != null)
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
                if (_config != null)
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
                if (_config != null)
                {
                    _config.TextValueAlign = _cmbConkyAlign.SelectedIndex;
                    _pnlPreview.Invalidate();
                }
            };
            _pnlConkyCustom.Controls.Add(_cmbConkyAlign);

            // Linha 4: Caixa Alta
            _chkConkyUpperCase = CreateCheck("🔠 Forçar Caixa Alta (MAIÚSCULO)", false, 6, 96, (chk) =>
            {
                if (_config != null)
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
                if (_config != null)
                {
                    _config.DateTime24HourFormat = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Alterna entre formato 24h (15:24) e 12h AM/PM (03:24 PM)");
            _chkDateTime24Hour.Width = 76;
            _pnlDateTimeCustom.Controls.Add(_chkDateTime24Hour);

            _chkDateTimeSeconds = CreateCheck("Segundos", true, 84, 8, (chk) =>
            {
                if (_config != null)
                {
                    _config.DateTimeShowSeconds = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Exibir os segundos no mostrador digital");
            _chkDateTimeSeconds.Width = 80;
            _pnlDateTimeCustom.Controls.Add(_chkDateTimeSeconds);

            _chkDateTimeStackHourMinute = CreateCheck("Empilhar H/M", false, 166, 8, (chk) =>
            {
                if (_config != null)
                {
                    _config.DateTimeStackHourMinute = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Quebra a linha empilhando a hora sobre os minutos verticalmente");
            _chkDateTimeStackHourMinute.Width = 100;
            _pnlDateTimeCustom.Controls.Add(_chkDateTimeStackHourMinute);

            _chkDateTimeAutoScale = CreateCheck("📐 Auto-ajustar", true, 270, 8, (chk) =>
            {
                if (_config != null)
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
                if (_config != null)
                {
                    _config.DateTimeFontSize = _cmbDateTimeFontSize.SelectedIndex switch
                    {
                        1 => 14f, 2 => 18f, 3 => 22f, 4 => 26f, 5 => 32f, 6 => 40f, _ => 0f
                    };
                    _pnlPreview.Invalidate();
                }
            };
            _pnlDateTimeCustom.Controls.Add(_cmbDateTimeFontSize);

            _chkDateTimeBold = CreateCheck("B", true, 262, 36, (chk) => { if (_config != null) { _config.DateTimeFontBold = chk; _pnlPreview.Invalidate(); } }, "Negrito (Bold)");
            _chkDateTimeBold.Width = 30;
            _chkDateTimeBold.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            _pnlDateTimeCustom.Controls.Add(_chkDateTimeBold);

            _chkDateTimeItalic = CreateCheck("I", false, 294, 36, (chk) => { if (_config != null) { _config.DateTimeFontItalic = chk; _pnlPreview.Invalidate(); } }, "Itálico (Italic)");
            _chkDateTimeItalic.Width = 26;
            _chkDateTimeItalic.Font = new Font("Segoe UI", 8f, FontStyle.Italic);
            _pnlDateTimeCustom.Controls.Add(_chkDateTimeItalic);

            _chkDateTimeUnderline = CreateCheck("U", false, 322, 36, (chk) => { if (_config != null) { _config.DateTimeFontUnderline = chk; _pnlPreview.Invalidate(); } }, "Sublinhado (Underline)");
            _chkDateTimeUnderline.Width = 30;
            _chkDateTimeUnderline.Font = new Font("Segoe UI", 8f, FontStyle.Underline);
            _pnlDateTimeCustom.Controls.Add(_chkDateTimeUnderline);

            _chkDateTimeStrikeout = CreateCheck("S", false, 354, 36, (chk) => { if (_config != null) { _config.DateTimeFontStrikeout = chk; _pnlPreview.Invalidate(); } }, "Tachado (Strikeout)");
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
                if (_config != null)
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
                if (_config != null)
                {
                    _config.DateTimeTextAlign = _cmbDateTimeAlign.SelectedIndex;
                    _pnlPreview.Invalidate();
                }
            };
            _pnlDateTimeCustom.Controls.Add(_cmbDateTimeAlign);

            _chkDateTimeShowTime = CreateCheck("⏰ Hora", true, 238, 66, (chk) =>
            {
                if (_config != null)
                {
                    _config.DateTimeShowTime = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Exibir os dígitos do relógio");
            _chkDateTimeShowTime.Width = 64;
            _pnlDateTimeCustom.Controls.Add(_chkDateTimeShowTime);

            _chkDateTimeShowDay = CreateCheck("📅 Dia", true, 304, 66, (chk) =>
            {
                if (_config != null)
                {
                    _config.DateTimeShowDayOfWeek = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Exibir o nome do dia da semana (ex: Sexta-feira)");
            _chkDateTimeShowDay.Width = 58;
            _pnlDateTimeCustom.Controls.Add(_chkDateTimeShowDay);

            _chkDateTimeShowDate = CreateCheck("📆 Data", true, 364, 66, (chk) =>
            {
                if (_config != null)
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
                if (_config != null)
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

            var lblCalToday = new Label { Text = "🟢 Cor de Hoje:", Location = new Point(6, 14), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _pnlCalendarCustom.Controls.Add(lblCalToday);

            _pnlCalTodayColorPreview = new Panel
            {
                Location = new Point(108, 12),
                Size = new Size(26, 22),
                BackColor = Color.FromArgb(0, 230, 118),
                BorderStyle = BorderStyle.FixedSingle,
                Cursor = Cursors.Hand
            };
            _tip.SetToolTip(_pnlCalTodayColorPreview, "Clique para escolher a cor de destaque do dia atual");
            _pnlCalTodayColorPreview.Click += (s, e) =>
            {
                using var cd = new ColorDialog { Color = _pnlCalTodayColorPreview.BackColor };
                if (cd.ShowDialog() == DialogResult.OK && _config != null)
                {
                    _pnlCalTodayColorPreview.BackColor = cd.Color;
                    _config.CalendarHighlightTodayColorHex = $"#{cd.Color.R:X2}{cd.Color.G:X2}{cd.Color.B:X2}";
                    _pnlPreview.Invalidate();
                }
            };
            _pnlCalendarCustom.Controls.Add(_pnlCalTodayColorPreview);

            var lblCalWeekend = new Label { Text = "🔴 Finais de Semana:", Location = new Point(155, 14), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _pnlCalendarCustom.Controls.Add(lblCalWeekend);

            _pnlCalWeekendColorPreview = new Panel
            {
                Location = new Point(285, 12),
                Size = new Size(26, 22),
                BackColor = Color.FromArgb(255, 82, 82),
                BorderStyle = BorderStyle.FixedSingle,
                Cursor = Cursors.Hand
            };
            _tip.SetToolTip(_pnlCalWeekendColorPreview, "Clique para escolher a cor dos sábados e domingos");
            _pnlCalWeekendColorPreview.Click += (s, e) =>
            {
                using var cd = new ColorDialog { Color = _pnlCalWeekendColorPreview.BackColor };
                if (cd.ShowDialog() == DialogResult.OK && _config != null)
                {
                    _pnlCalWeekendColorPreview.BackColor = cd.Color;
                    _config.CalendarWeekendColorHex = $"#{cd.Color.R:X2}{cd.Color.G:X2}{cd.Color.B:X2}";
                    _pnlPreview.Invalidate();
                }
            };
            _pnlCalendarCustom.Controls.Add(_pnlCalWeekendColorPreview);

            _chkCalHighlightWeekend = CreateCheck("Destacar Finais de Semana", true, 6, 50, (chk) =>
            {
                if (_config != null)
                {
                    _config.CalendarWeekendColorHex = chk ? "#FF5252" : "";
                    _pnlPreview.Invalidate();
                }
            }, "Aplica cor diferenciada para sábado e domingo");
            _pnlCalendarCustom.Controls.Add(_chkCalHighlightWeekend);

            _chkCalDividers = CreateCheck("Linhas Divisórias", true, 200, 50, (chk) =>
            {
                if (_config != null)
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
                if (_config != null)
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
                if (_config != null)
                {
                    _config.WeatherCity = _txtWeatherCity.Text.Trim();
                    _pnlPreview.Invalidate();
                }
            };
            _pnlWeatherCustom.Controls.Add(_txtWeatherCity);

            _chkWeatherShowIcons = CreateCheck("Ícones Climáticos", true, 6, 46, (chk) =>
            {
                if (_config != null)
                {
                    _config.WeatherShowIcons = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Exibir ilustrações vetoriais do clima (Sol, Nuvens, Chuva)");
            _chkWeatherShowIcons.Width = 125;
            _pnlWeatherCustom.Controls.Add(_chkWeatherShowIcons);

            _chkWeatherShowMinMax = CreateCheck("Temp. Mín/Máx", true, 136, 46, (chk) =>
            {
                if (_config != null)
                {
                    _config.WeatherShowMinMax = chk;
                    _pnlPreview.Invalidate();
                }
            }, "Exibir temperaturas máxima e mínima diárias");
            _chkWeatherShowMinMax.Width = 115;
            _pnlWeatherCustom.Controls.Add(_chkWeatherShowMinMax);

            _chkWeatherShowPrecip = CreateCheck("Chuva %", true, 256, 46, (chk) =>
            {
                if (_config != null)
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
                if (_config != null)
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
            _cmbNotesDisplayMode.Items.AddRange(new[] { "Atalhos / Teclas (2 Colunas)", "Bloco de Notas Livre" });
            _tip.SetToolTip(_cmbNotesDisplayMode, "Selecione o formato de exibição das anotações ou atalhos");
            _cmbNotesDisplayMode.SelectedIndexChanged += (s, e) =>
            {
                if (_config != null)
                {
                    _config.NotesDisplayMode = _cmbNotesDisplayMode.SelectedIndex;
                    _pnlPreview.Invalidate();
                }
            };
            _pnlNotesCustom.Controls.Add(_cmbNotesDisplayMode);

            var lblLCol = new Label { Text = "Teclas:", Location = new Point(236, 10), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlNotesCustom.Controls.Add(lblLCol);

            _pnlNotesLeftColorPreview = new Panel
            {
                Location = new Point(282, 7),
                Size = new Size(20, 20),
                BackColor = Color.FromArgb(0, 230, 255),
                BorderStyle = BorderStyle.FixedSingle,
                Cursor = Cursors.Hand
            };
            _tip.SetToolTip(_pnlNotesLeftColorPreview, "Clique para alterar a cor dos atalhos / coluna esquerda");
            _pnlNotesLeftColorPreview.Click += (s, e) =>
            {
                using var cd = new ColorDialog { Color = _pnlNotesLeftColorPreview.BackColor };
                if (cd.ShowDialog() == DialogResult.OK && _config != null)
                {
                    _pnlNotesLeftColorPreview.BackColor = cd.Color;
                    _config.NotesLeftColorHex = $"#{cd.Color.R:X2}{cd.Color.G:X2}{cd.Color.B:X2}";
                    _pnlPreview.Invalidate();
                }
            };
            _pnlNotesCustom.Controls.Add(_pnlNotesLeftColorPreview);

            var lblRCol = new Label { Text = "Ações:", Location = new Point(310, 10), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _pnlNotesCustom.Controls.Add(lblRCol);

            _pnlNotesRightColorPreview = new Panel
            {
                Location = new Point(356, 7),
                Size = new Size(20, 20),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Cursor = Cursors.Hand
            };
            _tip.SetToolTip(_pnlNotesRightColorPreview, "Clique para alterar a cor das ações / coluna direita");
            _pnlNotesRightColorPreview.Click += (s, e) =>
            {
                using var cd = new ColorDialog { Color = _pnlNotesRightColorPreview.BackColor };
                if (cd.ShowDialog() == DialogResult.OK && _config != null)
                {
                    _pnlNotesRightColorPreview.BackColor = cd.Color;
                    _config.NotesRightColorHex = $"#{cd.Color.R:X2}{cd.Color.G:X2}{cd.Color.B:X2}";
                    _pnlPreview.Invalidate();
                }
            };
            _pnlNotesCustom.Controls.Add(_pnlNotesRightColorPreview);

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
                if (_config != null)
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
            _cmbAsciiVariant.Items.AddRange(new[] { "Neofetch Outline {PR}", "Cyber Shaded Block {PR}", "Banner Compacto {PR}" });
            _tip.SetToolTip(_cmbAsciiVariant, "Estilo da logo renderizada em arte ASCII");
            _cmbAsciiVariant.SelectedIndexChanged += (s, e) =>
            {
                if (_config != null)
                {
                    _config.AsciiLogoVariant = _cmbAsciiVariant.SelectedIndex;
                    _pnlPreview.Invalidate();
                }
            };
            _pnlAsciiLogoCustom.Controls.Add(_cmbAsciiVariant);

            _chkAsciiLogoHeader = CreateCheck("Exibir no Topo da Tabela Conky", false, 6, 44, (chk) =>
            {
                if (_config != null)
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

        private void BuildColorsTab(Panel parent, Color fg)
        {
            // 1. Cor do Título e Textos (para contraste com background claro ou escuro)
            var lblTitCol = new Label { Text = "Cor do Título & Textos:", Location = new Point(10, 12), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            parent.Controls.Add(lblTitCol);

            _pnlTitleColorPreview = new Panel
            {
                Location = new Point(148, 9),
                Size = new Size(24, 22),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Cursor = Cursors.Hand
            };
            _tip.SetToolTip(_pnlTitleColorPreview, "Cor atual aplicada ao título e aos textos/valores");
            parent.Controls.Add(_pnlTitleColorPreview);

            var btnPickTitle = new Button
            {
                Text = "🎨 Escolher...",
                Location = new Point(176, 9),
                Size = new Size(84, 23),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                BackColor = Color.FromArgb(48, 48, 52),
                ForeColor = Color.White
            };
            btnPickTitle.FlatAppearance.BorderSize = 1;
            btnPickTitle.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 84);
            _tip.SetToolTip(btnPickTitle, "Abrir seletor avançado de cores do Windows");
            btnPickTitle.Click += (s, e) =>
            {
                if (_config == null) return;
                using var cd = new ColorDialog { Color = _config.GetTitleColor(), FullOpen = true };
                if (cd.ShowDialog() == DialogResult.OK)
                {
                    _config.TitleColorHex = $"#{cd.Color.R:X2}{cd.Color.G:X2}{cd.Color.B:X2}";
                    _pnlTitleColorPreview.BackColor = cd.Color;
                    _pnlPreview.Invalidate();
                }
            };
            parent.Controls.Add(btnPickTitle);

            // Atalhos rápidos para cor do título com caixas sólidas coloridas reais e tooltips
            int quickX = 268;
            AddQuickTitleColorBtn(parent, "#FFFFFF", "Branco Puro", ref quickX);
            AddQuickTitleColorBtn(parent, "#FFD600", "Amarelo Neon", ref quickX);
            AddQuickTitleColorBtn(parent, "#00E5FF", "Ciano Sci-Fi", ref quickX);
            AddQuickTitleColorBtn(parent, "#00E676", "Verde Matrix", ref quickX);
            AddQuickTitleColorBtn(parent, "#FF1744", "Vermelho Alerta", ref quickX);
            AddQuickTitleColorBtn(parent, "#1A1A1A", "Preto Grafite", ref quickX);

            // 2. Paletas Pré-definidas Rápidas
            var lblPal = new Label { Text = "Paletas Prontas:", Location = new Point(10, 36), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            parent.Controls.Add(lblPal);

            int palX = 10;
            int palY = 56;
            int palBtnW = 68;
            AddPaletteBtn(parent, "⚡ Neon", palBtnW, palY, ref palX, new[] { "#00E5FF", "#00E676", "#FFD600", "#FF3D00", "#E040FB" }, "Paleta com ciano, verde, amarelo, laranja e magenta brilhantes");
            AddPaletteBtn(parent, "🟩 Matrix", palBtnW, palY, ref palX, new[] { "#00E676", "#00C853", "#69F0AE", "#B9F6CA", "#007E33" }, "Tons degradê de verde digital Matrix");
            AddPaletteBtn(parent, "🟦 Ciano", palBtnW, palY, ref palX, new[] { "#00E5FF", "#00B0FF", "#80D8FF", "#0091EA", "#40C4FF" }, "Tons de azul e ciano sci-fi");
            AddPaletteBtn(parent, "🟧 Âmbar", palBtnW, palY, ref palX, new[] { "#FF9100", "#FF6D00", "#FFA000", "#FFD54F", "#FFB74D" }, "Tons retrô de âmbar e laranja");
            AddPaletteBtn(parent, "⬜ Minimal", palBtnW, palY, ref palX, new[] { "#FFFFFF", "#E0E0E0", "#BDBDBD", "#9E9E9E", "#757575" }, "Tons monocromáticos de branco e cinza");
            AddPaletteBtn(parent, "🟥 Fogo", palBtnW, palY, ref palX, new[] { "#FF1744", "#D50000", "#FF5252", "#FF8A80", "#B71C1C" }, "Tons intensos de vermelho e carmesim");

            // 3. Cor da Moldura e Cor das Linhas Divisórias
            var lblBorderCol = new Label { Text = "🖼️ Cor Moldura:", Location = new Point(10, 86), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            parent.Controls.Add(lblBorderCol);

            Action pickBorderColor = () =>
            {
                if (_config == null) return;
                using var cd = new ColorDialog { Color = _config.GetBorderColor(), FullOpen = true };
                if (cd.ShowDialog() == DialogResult.OK)
                {
                    _config.BorderColorHex = $"#{cd.Color.R:X2}{cd.Color.G:X2}{cd.Color.B:X2}";
                    _pnlBorderColorPreview.BackColor = cd.Color;
                    _pnlPreview.Invalidate();
                }
            };

            _pnlBorderColorPreview = new Panel
            {
                Location = new Point(110, 84),
                Size = new Size(22, 20),
                BackColor = Master.biblioteca.borderColor,
                BorderStyle = BorderStyle.FixedSingle,
                Cursor = Cursors.Hand
            };
            _tip.SetToolTip(_pnlBorderColorPreview, "Clique para escolher a cor da moldura de contorno");
            _pnlBorderColorPreview.Click += (s, e) => pickBorderColor();
            parent.Controls.Add(_pnlBorderColorPreview);

            var btnPickBorder = new Button
            {
                Text = "Escolher...",
                Location = new Point(136, 83),
                Size = new Size(72, 22),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                BackColor = Color.FromArgb(48, 48, 52),
                ForeColor = Color.White
            };
            btnPickBorder.FlatAppearance.BorderSize = 1;
            btnPickBorder.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 84);
            btnPickBorder.Click += (s, e) => pickBorderColor();
            parent.Controls.Add(btnPickBorder);

            var lblDivCol = new Label { Text = "➖ Cor Divisores:", Location = new Point(230, 86), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            parent.Controls.Add(lblDivCol);

            Action pickDividerColor = () =>
            {
                if (_config == null) return;
                using var cd = new ColorDialog { Color = _config.GetDividerColor(), FullOpen = true };
                if (cd.ShowDialog() == DialogResult.OK)
                {
                    _config.DividerColorHex = $"#{cd.Color.R:X2}{cd.Color.G:X2}{cd.Color.B:X2}";
                    _pnlDividerColorPreview.BackColor = cd.Color;
                    _pnlPreview.Invalidate();
                }
            };

            _pnlDividerColorPreview = new Panel
            {
                Location = new Point(334, 84),
                Size = new Size(22, 20),
                BackColor = Color.FromArgb(60, 255, 255, 255),
                BorderStyle = BorderStyle.FixedSingle,
                Cursor = Cursors.Hand
            };
            _tip.SetToolTip(_pnlDividerColorPreview, "Clique para escolher a cor das linhas divisórias");
            _pnlDividerColorPreview.Click += (s, e) => pickDividerColor();
            parent.Controls.Add(_pnlDividerColorPreview);

            var btnPickDivider = new Button
            {
                Text = "Escolher...",
                Location = new Point(360, 83),
                Size = new Size(72, 22),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                BackColor = Color.FromArgb(48, 48, 52),
                ForeColor = Color.White
            };
            btnPickDivider.FlatAppearance.BorderSize = 1;
            btnPickDivider.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 84);
            btnPickDivider.Click += (s, e) => pickDividerColor();
            parent.Controls.Add(btnPickDivider);

            // 4. Cores das Séries / Sensores Individuais (Clique para alterar cada um)
            var lblInd = new Label { Text = "Personalizar Cores de Cada Sensor / Disco:", Location = new Point(10, 114), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            parent.Controls.Add(lblInd);

            _pnlSeriesContainer = new Panel
            {
                Location = new Point(10, 134),
                Size = new Size(440, 74),
                AutoScroll = false,
                BackColor = Color.FromArgb(24, 24, 26)
            };

            _flpSeriesColorPickers = new FlowLayoutPanel
            {
                Location = new Point(0, 0),
                Width = 430,
                MinimumSize = new Size(430, 0),
                MaximumSize = new Size(430, 0),
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                AutoScroll = false,
                BackColor = Color.Transparent,
                Padding = new Padding(3),
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true
            };
            _pnlSeriesContainer.Controls.Add(_flpSeriesColorPickers);

            _pnlSeriesTrack = new Panel
            {
                Width = 8,
                Height = 72,
                Location = new Point(432, 0),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Right,
                BackColor = Master.biblioteca.DayNight == 1 ? Color.FromArgb(32, 32, 32) : Color.FromArgb(215, 215, 215),
                Visible = false,
                Cursor = Cursors.Hand
            };

            _pnlSeriesThumb = new Panel
            {
                Width = 8,
                Height = 24,
                Location = new Point(0, 0),
                BackColor = Master.biblioteca.DayNight == 1 ? Color.FromArgb(70, 70, 70) : Color.FromArgb(170, 170, 170),
                Cursor = Cursors.Hand
            };
            _pnlSeriesTrack.Controls.Add(_pnlSeriesThumb);
            _pnlSeriesContainer.Controls.Add(_pnlSeriesTrack);
            _pnlSeriesTrack.BringToFront();

            parent.Controls.Add(_pnlSeriesContainer);

            WireSeriesScrollEvents();
        }

        private void WireSeriesScrollEvents()
        {
            _pnlSeriesThumb.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    _isDraggingSeriesThumb = true;
                    _dragSeriesStartY = Cursor.Position.Y;
                    _dragStartSeriesThumbY = _pnlSeriesThumb.Top;
                    _pnlSeriesThumb.Capture = true;
                }
            };

            _pnlSeriesThumb.MouseMove += (s, e) =>
            {
                if (_isDraggingSeriesThumb)
                {
                    int delta = Cursor.Position.Y - _dragSeriesStartY;
                    int visibleH = _pnlSeriesContainer.Height;
                    int thumbH = _pnlSeriesThumb.Height;
                    int maxThumbTop = visibleH - thumbH;
                    int newThumbTop = Math.Clamp(_dragStartSeriesThumbY + delta, 0, maxThumbTop);

                    _pnlSeriesThumb.Top = newThumbTop;

                    int totalH = _flpSeriesColorPickers.Height;
                    int maxScroll = Math.Max(0, totalH - visibleH);
                    if (maxThumbTop > 0 && maxScroll > 0)
                    {
                        _seriesScrollOffset = (int)((float)newThumbTop / maxThumbTop * maxScroll);
                        _flpSeriesColorPickers.Top = -_seriesScrollOffset;
                    }
                }
            };

            _pnlSeriesThumb.MouseUp += (s, e) =>
            {
                _isDraggingSeriesThumb = false;
                _pnlSeriesThumb.Capture = false;
            };

            _pnlSeriesThumb.MouseCaptureChanged += (s, e) =>
            {
                if (!_pnlSeriesThumb.Capture)
                    _isDraggingSeriesThumb = false;
            };

            _pnlSeriesTrack.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    int visibleH = _pnlSeriesContainer.Height;
                    int thumbH = _pnlSeriesThumb.Height;
                    int maxThumbTop = visibleH - thumbH;
                    int clickY = e.Y - (thumbH / 2);
                    int newThumbTop = Math.Clamp(clickY, 0, maxThumbTop);

                    int totalH = _flpSeriesColorPickers.Height;
                    int maxScroll = Math.Max(0, totalH - visibleH);

                    if (maxThumbTop > 0 && maxScroll > 0)
                    {
                        _seriesScrollOffset = (int)((float)newThumbTop / maxThumbTop * maxScroll);
                        _pnlSeriesThumb.Top = newThumbTop;
                        _flpSeriesColorPickers.Top = -_seriesScrollOffset;
                    }

                    _isDraggingSeriesThumb = true;
                    _dragSeriesStartY = Cursor.Position.Y;
                    _dragStartSeriesThumbY = _pnlSeriesThumb.Top;
                    _pnlSeriesThumb.Capture = true;
                }
            };

            _pnlSeriesTrack.MouseUp += (s, e) =>
            {
                _isDraggingSeriesThumb = false;
                _pnlSeriesThumb.Capture = false;
            };

            _pnlSeriesContainer.MouseWheel += OnSeriesMouseWheel;
            _flpSeriesColorPickers.MouseWheel += OnSeriesMouseWheel;
        }

        private void OnSeriesMouseWheel(object? sender, MouseEventArgs e)
        {
            if (_pnlSeriesTrack == null || !_pnlSeriesTrack.Visible) return;

            int visibleH = _pnlSeriesContainer.Height;
            int totalH = _flpSeriesColorPickers.Height;
            int maxScroll = Math.Max(0, totalH - visibleH);
            if (maxScroll <= 0) return;

            int step = 28;
            if (e.Delta > 0)
                _seriesScrollOffset = Math.Max(0, _seriesScrollOffset - step);
            else
                _seriesScrollOffset = Math.Min(maxScroll, _seriesScrollOffset + step);

            UpdateSeriesScrollbarPosition();
            if (e is HandledMouseEventArgs h)
                h.Handled = true;
        }

        private void UpdateSeriesScrollbarPosition()
        {
            if (_pnlSeriesContainer == null || _flpSeriesColorPickers == null || _pnlSeriesTrack == null) return;

            int visibleH = _pnlSeriesContainer.Height;
            int totalH = _flpSeriesColorPickers.Height;
            int maxScroll = Math.Max(0, totalH - visibleH);

            if (maxScroll <= 0)
            {
                _seriesScrollOffset = 0;
                _flpSeriesColorPickers.Top = 0;
                _pnlSeriesTrack.Visible = false;
                return;
            }

            _seriesScrollOffset = Math.Clamp(_seriesScrollOffset, 0, maxScroll);
            _flpSeriesColorPickers.Top = -_seriesScrollOffset;

            _pnlSeriesTrack.Visible = true;
            _pnlSeriesTrack.Height = visibleH;
            _pnlSeriesTrack.Left = _pnlSeriesContainer.Width - 8;

            int thumbH = Math.Max(18, (int)((float)visibleH / totalH * visibleH));
            _pnlSeriesThumb.Height = thumbH;

            int maxThumbTop = visibleH - thumbH;
            if (maxThumbTop > 0 && maxScroll > 0)
                _pnlSeriesThumb.Top = (int)((float)_seriesScrollOffset / maxScroll * maxThumbTop);
            else
                _pnlSeriesThumb.Top = 0;

            _pnlSeriesTrack.BringToFront();
        }

        private void AddQuickTitleColorBtn(Control parent, string hex, string name, ref int x)
        {
            Color col = ColorTranslator.FromHtml(hex);
            var btn = new Button
            {
                Text = "",
                Location = new Point(x, 9),
                Size = new Size(24, 22),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                BackColor = col
            };
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = Color.FromArgb(90, 90, 90);
            _tip.SetToolTip(btn, $"{name} ({hex})");

            btn.Click += (s, e) =>
            {
                if (_config == null) return;
                _config.TitleColorHex = hex;
                _pnlTitleColorPreview.BackColor = col;
                _pnlPreview.Invalidate();
            };
            parent.Controls.Add(btn);
            x += 28;
        }

        private void BuildDimensionsTab(Panel parent, Color fg)
        {
            // Linha 1: Tamanho (Largura x Altura)
            var lblDim = new Label { Text = "Tamanho do Widget (Largura x Altura):", Location = new Point(12, 12), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            parent.Controls.Add(lblDim);

            _nudWidth = new NumericUpDown { Location = new Point(255, 10), Width = 70, Minimum = 100, Maximum = 900, Value = 220 };
            _tip.SetToolTip(_nudWidth, "Largura total do widget em pixels");
            _nudWidth.ValueChanged += (s, e) => { if (_config != null) { _config.Width = (int)_nudWidth.Value; _pnlPreview.Invalidate(); } };
            parent.Controls.Add(_nudWidth);

            var lblX = new Label { Text = "x", Location = new Point(332, 12), AutoSize = true, ForeColor = Color.White };
            parent.Controls.Add(lblX);

            _nudHeight = new NumericUpDown { Location = new Point(350, 10), Width = 70, Minimum = 40, Maximum = 600, Value = 85 };
            _tip.SetToolTip(_nudHeight, "Altura total do widget em pixels");
            _nudHeight.ValueChanged += (s, e) => { if (_config != null) { _config.Height = (int)_nudHeight.Value; _pnlPreview.Invalidate(); } };
            parent.Controls.Add(_nudHeight);

            // Linha 2: Espessura da Linha do Gráfico
            var lblThick = new Label { Text = "Espessura da Linha do Gráfico:", Location = new Point(12, 50), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            parent.Controls.Add(lblThick);

            _tbThickness = new TrackBar
            {
                Location = new Point(220, 46),
                Width = 175,
                Minimum = 1,
                Maximum = 6,
                Value = 2,
                BackColor = Color.FromArgb(32, 32, 34)
            };
            _lblThicknessVal = new Label { Text = "2 px", Location = new Point(400, 50), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _tip.SetToolTip(_tbThickness, "Espessura dos traços e curvas do gráfico (1px a 6px)");
            _tbThickness.Scroll += (s, e) =>
            {
                if (_config != null)
                {
                    _config.LineThickness = _tbThickness.Value;
                    _lblThicknessVal.Text = $"{_config.LineThickness:0.#} px";
                    _pnlPreview.Invalidate();
                }
            };
            parent.Controls.Add(_tbThickness);
            parent.Controls.Add(_lblThicknessVal);

            // Linha 3: Espessura da Moldura
            var lblBorderThick = new Label { Text = "Espessura da Moldura:", Location = new Point(12, 88), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            parent.Controls.Add(lblBorderThick);

            _tbBorderThickness = new TrackBar
            {
                Location = new Point(220, 84),
                Width = 175,
                Minimum = 1,
                Maximum = 6,
                Value = 1,
                BackColor = Color.FromArgb(32, 32, 34)
            };
            _lblBorderThicknessVal = new Label { Text = "1 px", Location = new Point(400, 88), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _tip.SetToolTip(_tbBorderThickness, "Espessura da borda da moldura estilo formulário (1px a 6px)");
            _tbBorderThickness.Scroll += (s, e) =>
            {
                if (_config != null)
                {
                    _config.BorderThickness = _tbBorderThickness.Value;
                    _lblBorderThicknessVal.Text = $"{_config.BorderThickness} px";
                    _pnlPreview.Invalidate();
                }
            };
            parent.Controls.Add(_tbBorderThickness);
            parent.Controls.Add(_lblBorderThicknessVal);

            // Linha 4: Opacidade da Moldura
            var lblBorderOp = new Label { Text = "Opacidade da Moldura:", Location = new Point(12, 126), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            parent.Controls.Add(lblBorderOp);

            _tbBorderOpacity = new TrackBar
            {
                Location = new Point(220, 122),
                Width = 175,
                Minimum = 0,
                Maximum = 255,
                Value = 255,
                BackColor = Color.FromArgb(32, 32, 34)
            };
            _lblBorderOpacityVal = new Label { Text = "100%", Location = new Point(400, 126), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _tip.SetToolTip(_tbBorderOpacity, "Nível de transparência da moldura externa do widget (0% a 100%)");
            _tbBorderOpacity.Scroll += (s, e) =>
            {
                if (_config != null)
                {
                    _config.BorderOpacity = (byte)_tbBorderOpacity.Value;
                    _lblBorderOpacityVal.Text = $"{(int)(_config.BorderOpacity / 255f * 100)}%";
                    _pnlPreview.Invalidate();
                }
            };
            parent.Controls.Add(_tbBorderOpacity);
            parent.Controls.Add(_lblBorderOpacityVal);

            // Linha 5: Opacidade do Fundo / Área
            var lblOp = new Label { Text = "Opacidade do Fundo / Área:", Location = new Point(12, 164), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            parent.Controls.Add(lblOp);

            _tbOpacity = new TrackBar
            {
                Location = new Point(220, 160),
                Width = 175,
                Minimum = 0,
                Maximum = 255,
                Value = 15,
                BackColor = Color.FromArgb(32, 32, 34)
            };
            _lblOpacityVal = new Label { Text = "6%", Location = new Point(400, 164), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _tip.SetToolTip(_tbOpacity, "Nível de transparência do preenchimento da área e do fundo (0% a 100%)");
            _tbOpacity.Scroll += (s, e) =>
            {
                if (_config != null)
                {
                    _config.AreaOpacity = (byte)_tbOpacity.Value;
                    _lblOpacityVal.Text = $"{(int)(_config.AreaOpacity / 255f * 100)}%";
                    _pnlPreview.Invalidate();
                }
            };
            parent.Controls.Add(_tbOpacity);
            parent.Controls.Add(_lblOpacityVal);
        }

        private void DesktopHudEditorForm_Paint(object? sender, PaintEventArgs e)
        {
            // O contorno externo é responsabilidade exclusiva do MasterForm.
            // Aqui mantemos a região nula para não gerar borda/recorte interno duplicado.
            this.Region = null;
        }

        public void Cfg_Style()
        {
            bool isDark = Master.biblioteca.DayNight == 1;
            Color bg = isDark ? Color.FromArgb(40, 40, 40) : Color.FromArgb(224, 224, 224);
            Color fg = isDark ? Color.White : Color.Black;

            _panelTop.BackColor = bg;
            _lblTitle.ForeColor = fg;
            _btnClose.IconColor = fg;
            this.BackColor = isDark ? Color.FromArgb(30, 30, 30) : Color.FromArgb(240, 240, 240);
            this.Opacity = Master.biblioteca.SystemOpacity;
            this.Invalidate();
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
            var chk = new CheckBox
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
                if (_config == null) return;
                for (int i = 0; i < _config.Series.Count; i++)
                {
                    _config.Series[i].ColorHex = colors[i % colors.Length];
                }
                RebuildSeriesColorPickers();
                _pnlPreview.Invalidate();
            };

            parent.Controls.Add(btn);
            x += width + 6;
        }

        private Color ApplyPreviewTextGlow(Color baseColor)
        {
            if (_config == null || !_config.GlowTargetText) return baseColor;
            bool isBreathing = _config.EnableBreathingEffect || _config.EnableHoverGlowEffect;
            bool isBadContact = _config.EnableBadContactEffect && _previewFlickerBurstTicks > 0;
            if (!isBreathing && !isBadContact) return baseColor;

            float factor = isBreathing ? _previewGlowAlpha : 1.0f;
            if (_config.EnableBadContactEffect && _config.GlowTargetText)
            {
                factor *= _previewFlickerFactor;
            }
            factor = Math.Clamp(factor, 0.05f, 1.3f);
            float bloom = Math.Max(0f, (factor - 0.75f) / 0.25f) * 0.25f;
            int r = (int)Math.Clamp(baseColor.R * factor + (255 - baseColor.R) * bloom, 0, 255);
            int g = (int)Math.Clamp(baseColor.G * factor + (255 - baseColor.G) * bloom, 0, 255);
            int b = (int)Math.Clamp(baseColor.B * factor + (255 - baseColor.B) * bloom, 0, 255);
            int a = (int)Math.Clamp(baseColor.A * factor, 20, 255);
            return Color.FromArgb(a, r, g, b);
        }

        private void DrawPreviewBorderAndGlow(Graphics g, int w, int h)
        {
            if (_config == null) return;
            bool isBreathing = _config.EnableBreathingEffect || _config.EnableHoverGlowEffect;
            bool isBadContact = _config.EnableBadContactEffect && _previewFlickerBurstTicks > 0;
            bool isGlowOnBorder = (isBreathing || isBadContact) && _config.GlowTargetBorder;
            bool shouldDrawBorder = _config.ShowBorder || isGlowOnBorder;

            if (!shouldDrawBorder) return;

            Color bColor = _config.GetBorderColor();
            if (!_config.ShowBorder)
            {
                bColor = Color.FromArgb(200, Master.biblioteca.borderColor);
            }

            int bThick = Math.Max(1, _config.BorderThickness);

            if (isGlowOnBorder)
            {
                float factor = isBreathing ? _previewGlowAlpha : 1.0f;
                if (_config.EnableBadContactEffect && _config.GlowTargetBorder)
                {
                    factor *= _previewFlickerFactor;
                }
                factor = Math.Clamp(factor, 0.05f, 1.3f);

                int haloAlpha = (int)Math.Clamp(bColor.A * factor * 0.45f, 5, 200);
                using var haloPen = new Pen(Color.FromArgb(haloAlpha, bColor.R, bColor.G, bColor.B), bThick + 2.5f);
                float hOff = (bThick + 2.5f - 1) / 2f;
                g.DrawRectangle(haloPen, hOff, hOff, w - (bThick + 2.5f), h - (bThick + 2.5f));

                int mainAlpha = (int)Math.Clamp(bColor.A * factor, 15, 255);
                using var borderPen = new Pen(Color.FromArgb(mainAlpha, bColor.R, bColor.G, bColor.B), bThick);
                float offset = (bThick - 1) / 2f;
                g.DrawRectangle(borderPen, offset, offset, w - bThick, h - bThick);
            }
            else if (_config.ShowBorder)
            {
                using var borderPen = new Pen(bColor, bThick);
                float offset = (bThick - 1) / 2f;
                g.DrawRectangle(borderPen, offset, offset, w - bThick, h - bThick);
            }
        }

        private void DrawPreview(object? sender, PaintEventArgs e)
        {
            if (_config == null) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            int w = _pnlPreview.ClientSize.Width;
            int h = _pnlPreview.ClientSize.Height;
            if (w <= 10 || h <= 10) return;

            // Estilos de Visualização Especializados em Preview
            if (_config.GraphStyle == HudGraphStyle.TextTableConky)
            {
                DrawTextTableConkyPreview(g, w, h);
                return;
            }
            if (_config.GraphStyle == HudGraphStyle.DateTimeDigital)
            {
                DrawDateTimeDigitalPreview(g, w, h);
                return;
            }
            if (_config.GraphStyle == HudGraphStyle.CalendarMonth)
            {
                DrawCalendarMonthPreview(g, w, h);
                return;
            }
            if (_config.GraphStyle == HudGraphStyle.WeatherForecast)
            {
                DrawWeatherForecastPreview(g, w, h);
                return;
            }
            if (_config.GraphStyle == HudGraphStyle.NotesCheatSheet)
            {
                DrawNotesCheatSheetPreview(g, w, h);
                return;
            }
            if (_config.GraphStyle == HudGraphStyle.AsciiLogoNeofetch)
            {
                DrawAsciiLogoNeofetchPreview(g, w, h);
                return;
            }

            using var font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            var (plotArea, legendArea) = CalculatePreviewLayout(g, font, w, h);

            bool isPolarStyle = _config.GraphStyle is HudGraphStyle.RadarSpider 
                or HudGraphStyle.CircleProgress 
                or HudGraphStyle.HalfGauge 
                or HudGraphStyle.DonutChart 
                or HudGraphStyle.Coxcomb 
                or HudGraphStyle.Equalizer
                or HudGraphStyle.LinearProgressBar
                or HudGraphStyle.VerticalProgressBar
                or HudGraphStyle.ArcGauge240
                or HudGraphStyle.FullCircularGauge
                or HudGraphStyle.Lollipop
                or HudGraphStyle.PieChart
                or HudGraphStyle.Waveform;

            // Linha base (apenas para gráficos retangulares/cartesianos)
            if (!isPolarStyle)
            {
                using var pBase = new Pen(Color.FromArgb(40, 255, 255, 255), 1f);
                g.DrawLine(pBase, plotArea.Left, plotArea.Bottom, plotArea.Right, plotArea.Bottom);
            }

            int seriesCount = _config.Series.Count;
            if (seriesCount == 0) return;

            int historyCount = Math.Max(20, Math.Min(plotArea.Width / 4, 60));
            float xStep = (float)plotArea.Width / Math.Max(1, historyCount - 1);

            // Desenha conforme o estilo selecionado
            switch (_config.GraphStyle)
            {
                case HudGraphStyle.Equalizer:
                    DrawEqualizerStyle(g, plotArea);
                    break;
                case HudGraphStyle.Bars:
                    DrawBarsStyle(g, plotArea, historyCount, xStep);
                    break;
                case HudGraphStyle.Dots:
                    DrawDotsStyle(g, plotArea, historyCount, xStep);
                    break;
                case HudGraphStyle.DigitalStep:
                    DrawDigitalStepStyle(g, plotArea, historyCount, xStep);
                    break;
                case HudGraphStyle.RadarSpider:
                    DrawRadarSpiderStyle(g, plotArea);
                    break;
                case HudGraphStyle.CircleProgress:
                    DrawCircleProgressStyle(g, plotArea);
                    break;
                case HudGraphStyle.HalfGauge:
                    DrawHalfGaugeStyle(g, plotArea);
                    break;
                case HudGraphStyle.DonutChart:
                    DrawDonutChartStyle(g, plotArea);
                    break;
                case HudGraphStyle.Coxcomb:
                    DrawCoxcombStyle(g, plotArea);
                    break;
                case HudGraphStyle.LinearProgressBar:
                    DrawLinearProgressStyle(g, plotArea);
                    break;
                case HudGraphStyle.VerticalProgressBar:
                    DrawVerticalProgressStyle(g, plotArea);
                    break;
                case HudGraphStyle.ArcGauge240:
                    DrawArcGauge240Style(g, plotArea);
                    break;
                case HudGraphStyle.FullCircularGauge:
                    DrawFullCircularGaugeStyle(g, plotArea);
                    break;
                case HudGraphStyle.Lollipop:
                    DrawLollipopStyle(g, plotArea);
                    break;
                case HudGraphStyle.PieChart:
                    DrawPieChartStyle(g, plotArea);
                    break;
                case HudGraphStyle.Waveform:
                    DrawWaveformStyle(g, plotArea, historyCount, xStep);
                    break;
                case HudGraphStyle.AreaGradient:
                case HudGraphStyle.SmoothLine:
                default:
                    DrawLineAndAreaStyle(g, plotArea, historyCount, xStep, _config.GraphStyle == HudGraphStyle.AreaGradient);
                    break;
            }

            // Cabeçalho e Legendas com Posicionamento e Quebra de Linha Automática
            if (!legendArea.IsEmpty)
            {
                DrawLegendPreview(g, legendArea, font);
            }

            // Título Independente (quando desacoplado dos sensores)
            DrawIndependentTitlePreview(g, font, w, h);

            // Moldura Estilo Formulário Principal com cor, espessura, opacidade e efeito glow
            DrawPreviewBorderAndGlow(g, w, h);
        }

        private void DrawLineAndAreaStyle(Graphics g, Rectangle plotArea, int historyCount, float xStep, bool fillArea)
        {
            for (int sIdx = 0; sIdx < _config.Series.Count; sIdx++)
            {
                var sCfg = _config.Series[sIdx];
                float[] history = HardwareMonitorService.Instance.GetHistory(sCfg.SensorId, historyCount);
                if (history.Length < 2) continue;

                Color baseColor = sCfg.GetColor();
                PointF[] points = new PointF[history.Length];

                for (int i = 0; i < history.Length; i++)
                {
                    int pointIndex = _config.IsReversed ? (history.Length - 1 - i) : i;
                    float val = Math.Clamp(history[pointIndex], 0f, 100f);
                    float normalized = val / 100f;
                    float px = plotArea.Left + (i * xStep);
                    float py = plotArea.Bottom - (normalized * (plotArea.Height - 4));
                    points[i] = new PointF(px, py);
                }

                if (fillArea && points.Length >= 2)
                {
                    using var fillPath = new System.Drawing.Drawing2D.GraphicsPath();
                    fillPath.AddCurve(points, 0.35f);
                    fillPath.AddLine(points[^1].X, plotArea.Bottom, points[0].X, plotArea.Bottom);
                    fillPath.CloseFigure();

                    Color topFill = Color.FromArgb(_config.AreaOpacity, baseColor);
                    Color botFill = Color.FromArgb(0, baseColor);
                    using var brush = new System.Drawing.Drawing2D.LinearGradientBrush(plotArea, topFill, botFill, System.Drawing.Drawing2D.LinearGradientMode.Vertical);
                    g.FillPath(brush, fillPath);
                }

                using var pen = new Pen(baseColor, _config.LineThickness) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round };
                g.DrawCurve(pen, points, 0.35f);
            }
        }

        private void DrawBarsStyle(Graphics g, Rectangle plotArea, int historyCount, float xStep)
        {
            int sCount = _config.Series.Count;
            float barW = Math.Max(1.5f, (xStep / sCount) - 0.5f);

            for (int sIdx = 0; sIdx < sCount; sIdx++)
            {
                var sCfg = _config.Series[sIdx];
                float[] history = HardwareMonitorService.Instance.GetHistory(sCfg.SensorId, historyCount);
                Color baseColor = sCfg.GetColor();

                using var brush = new SolidBrush(Color.FromArgb(Math.Max((int)_config.AreaOpacity, 160), baseColor));

                for (int i = 0; i < history.Length; i++)
                {
                    int pointIndex = _config.IsReversed ? (history.Length - 1 - i) : i;
                    float val = Math.Clamp(history[pointIndex], 0f, 100f);
                    float normalized = val / 100f;
                    float barH = Math.Max(2f, normalized * (plotArea.Height - 4));

                    float px = plotArea.Left + (i * xStep) + (sIdx * barW);
                    float py = plotArea.Bottom - barH;

                    g.FillRectangle(brush, px, py, barW, barH);
                }
            }
        }

        private void DrawEqualizerStyle(Graphics g, Rectangle plotArea)
        {
            int sCount = _config.Series.Count;
            float slotW = (float)plotArea.Width / sCount;
            float barW = Math.Max(4f, slotW - 3f);
            int numBlocks = 12;

            for (int sIdx = 0; sIdx < sCount; sIdx++)
            {
                var sCfg = _config.Series[sIdx];
                float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                float normalized = Math.Clamp(curVal / 100f, 0f, 1f);
                int activeBlocks = (int)Math.Round(normalized * numBlocks);

                Color baseColor = sCfg.GetColor();
                float x = plotArea.Left + (sIdx * slotW) + 1.5f;

                for (int b = 0; b < numBlocks; b++)
                {
                    float blockH = (float)(plotArea.Height - 4) / numBlocks - 1.5f;
                    float y = plotArea.Bottom - ((b + 1) * (blockH + 1.5f));

                    bool isActive = b < activeBlocks;
                    Color blockColor = isActive ? baseColor : Color.FromArgb(30, 255, 255, 255);

                    using var brush = new SolidBrush(blockColor);
                    g.FillRectangle(brush, x, y, barW, blockH);
                }
            }
        }

        private void DrawDigitalStepStyle(Graphics g, Rectangle plotArea, int historyCount, float xStep)
        {
            for (int sIdx = 0; sIdx < _config.Series.Count; sIdx++)
            {
                var sCfg = _config.Series[sIdx];
                float[] history = HardwareMonitorService.Instance.GetHistory(sCfg.SensorId, historyCount);
                if (history.Length < 2) continue;

                Color baseColor = sCfg.GetColor();
                using var pen = new Pen(baseColor, _config.LineThickness);

                for (int i = 0; i < history.Length - 1; i++)
                {
                    int p1 = _config.IsReversed ? (history.Length - 1 - i) : i;
                    int p2 = _config.IsReversed ? (history.Length - 2 - i) : (i + 1);

                    float y1 = plotArea.Bottom - (Math.Clamp(history[p1], 0f, 100f) / 100f * (plotArea.Height - 4));
                    float y2 = plotArea.Bottom - (Math.Clamp(history[p2], 0f, 100f) / 100f * (plotArea.Height - 4));
                    float x1 = plotArea.Left + (i * xStep);
                    float x2 = plotArea.Left + ((i + 1) * xStep);

                    g.DrawLine(pen, x1, y1, x2, y1);
                    g.DrawLine(pen, x2, y1, x2, y2);
                }
            }
        }

        private void DrawDotsStyle(Graphics g, Rectangle plotArea, int historyCount, float xStep)
        {
            for (int sIdx = 0; sIdx < _config.Series.Count; sIdx++)
            {
                var sCfg = _config.Series[sIdx];
                float[] history = HardwareMonitorService.Instance.GetHistory(sCfg.SensorId, historyCount);
                Color baseColor = sCfg.GetColor();

                using var brush = new SolidBrush(baseColor);
                float radius = Math.Max(2f, _config.LineThickness * 1.5f);

                for (int i = 0; i < history.Length; i++)
                {
                    int pointIndex = _config.IsReversed ? (history.Length - 1 - i) : i;
                    float val = Math.Clamp(history[pointIndex], 0f, 100f);
                    float px = plotArea.Left + (i * xStep);
                    float py = plotArea.Bottom - ((val / 100f) * (plotArea.Height - 4));

                    g.FillEllipse(brush, px - radius, py - radius, radius * 2, radius * 2);
                }
            }
        }

        private void DrawRadarSpiderStyle(Graphics g, Rectangle plotArea)
        {
            int sCount = _config.Series.Count;
            if (sCount == 0) return;

            float cx = plotArea.Left + plotArea.Width / 2f;
            float cy = plotArea.Top + plotArea.Height / 2f + 2f;
            float R = Math.Max(14f, Math.Min(plotArea.Width, plotArea.Height) / 2f - 8f);

            int numSpokes = _config.RadarSides > 0 ? _config.RadarSides : Math.Max(3, sCount);
            float baseRotRad = (float)(_config.RadarRotationAngle * Math.PI / 180.0);
            float seriesOffsetRad = _config.RadarSeparateSeriesRotation
                ? (_config.RadarSeriesAngleOffset > 0 ? (float)(_config.RadarSeriesAngleOffset * Math.PI / 180.0) : (float)((2.0 * Math.PI) / (numSpokes * Math.Max(1, sCount))))
                : 0f;

            // 1. Grade Poligonal Concêntrica e Eixos Radiais (Spokes)
            PointF[] outerPoly = new PointF[numSpokes];
            float[] angles = new float[numSpokes];

            for (int i = 0; i < numSpokes; i++)
            {
                float angle = (float)(-Math.PI / 2.0 + baseRotRad + (i * 2.0 * Math.PI / numSpokes));
                angles[i] = angle;
                outerPoly[i] = new PointF(cx + (float)Math.Cos(angle) * R, cy + (float)Math.Sin(angle) * R);
            }

            // Círculo/Polígono Exterior Limítrofe
            using (var outerPen = new Pen(Color.FromArgb(120, 210, 225, 240), 1.2f))
            {
                if (numSpokes >= 12)
                    g.DrawEllipse(outerPen, cx - R, cy - R, R * 2, R * 2);
                else
                    g.DrawPolygon(outerPen, outerPoly);
            }

            // Anéis Concêntricos de Grade (Grade Poligonal estilo ScottPlot)
            using (var gridPen = new Pen(Color.FromArgb(35, 200, 220, 230), 1f))
            using (var tickFont = new Font("Segoe UI", 6f))
            using (var tickBrush = new SolidBrush(Color.FromArgb(140, 200, 215, 230)))
            {
                float[] fractions = { 0.25f, 0.50f, 0.75f };
                int[] tickVals = { 25, 50, 75 };
                for (int fIdx = 0; fIdx < fractions.Length; fIdx++)
                {
                    float frac = fractions[fIdx];
                    float rFrac = R * frac;

                    if (numSpokes >= 12)
                    {
                        g.DrawEllipse(gridPen, cx - rFrac, cy - rFrac, rFrac * 2, rFrac * 2);
                    }
                    else
                    {
                        PointF[] gridPoly = new PointF[numSpokes];
                        for (int i = 0; i < numSpokes; i++)
                        {
                            gridPoly[i] = new PointF(cx + (float)Math.Cos(angles[i]) * rFrac, cy + (float)Math.Sin(angles[i]) * rFrac);
                        }
                        g.DrawPolygon(gridPen, gridPoly);
                    }
                    g.DrawString(tickVals[fIdx].ToString(), tickFont, tickBrush, cx + 2, cy - rFrac - 3);
                }
            }

            // Eixos Radiais (Spokes do centro até o polígono externo)
            using (var spokePen = new Pen(Color.FromArgb(45, 200, 220, 230), 1f))
            {
                for (int i = 0; i < numSpokes; i++)
                {
                    g.DrawLine(spokePen, cx, cy, outerPoly[i].X, outerPoly[i].Y);
                }
            }

            // 4. Polígonos de Dados com Cor Individual para Cada Série e Rotação Defasada
            byte opacity = Math.Clamp((byte)_config.AreaOpacity, (byte)35, (byte)180);

            for (int sIdx = 0; sIdx < sCount; sIdx++)
            {
                var sCfg = _config.Series[sIdx];
                Color sColor = sCfg.GetColor();
                float max = sCfg.MaxValue > 0 ? sCfg.MaxValue : 100f;
                float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                float[] hist = HardwareMonitorService.Instance.GetHistory(sCfg.SensorId, numSpokes);

                float currentSeriesShift = sIdx * seriesOffsetRad;
                PointF[] poly = new PointF[numSpokes];

                for (int i = 0; i < numSpokes; i++)
                {
                    float angle = (float)(-Math.PI / 2.0 + baseRotRad + currentSeriesShift + (i * 2.0 * Math.PI / numSpokes));
                    float v = (hist.Length > i && hist[i] > 0) ? hist[i] : curVal;
                    if (numSpokes > sCount && !_config.RadarSeparateSeriesRotation)
                    {
                        float harmonic = (float)(0.90 + 0.10 * Math.Sin(i * 1.8 + sIdx));
                        v *= harmonic;
                    }
                    float norm = Math.Clamp(v / max, 0.08f, 1f);
                    float r = R * norm;
                    poly[i] = new PointF(cx + (float)Math.Cos(angle) * r, cy + (float)Math.Sin(angle) * r);
                }

                // Preenchimento translúcido com a cor exclusiva deste HD/série
                using (var fillBrush = new SolidBrush(Color.FromArgb((int)(opacity * 0.40f), sColor)))
                {
                    g.FillPolygon(fillBrush, poly);
                }

                // Borda do polígono deste HD/série
                using (var strokePen = new Pen(sColor, Math.Max(1.4f, _config.LineThickness)) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round })
                {
                    g.DrawPolygon(strokePen, poly);
                }

                // Vértices luminosos
                using (var ptBrush = new SolidBrush(sColor))
                using (var ptInner = new SolidBrush(Color.White))
                {
                    foreach (var pt in poly)
                    {
                        g.FillEllipse(ptBrush, pt.X - 2.5f, pt.Y - 2.5f, 5f, 5f);
                        g.FillEllipse(ptInner, pt.X - 1.2f, pt.Y - 1.2f, 2.4f, 2.4f);
                    }
                }
            }
        }

        private void DrawHalfGaugeStyle(Graphics g, Rectangle plotArea)
        {
            int sCount = _config.Series.Count;
            if (sCount == 0) return;

            var sCfg = _config.Series[0];
            float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
            float max = sCfg.MaxValue > 0 ? sCfg.MaxValue : 100f;
            float norm = Math.Clamp(curVal / max, 0f, 1f);

            float cx = plotArea.Left + plotArea.Width / 2f;
            float cy = plotArea.Bottom - 6f;
            float R = Math.Max(20f, Math.Min(plotArea.Width / 2f, plotArea.Height) - 10f);
            float thickness = Math.Clamp(_config.LineThickness * 2.5f, 6f, 14f);
            RectangleF arcRect = new RectangleF(cx - R, cy - R, R * 2, R * 2);

            using (var bgPen = new Pen(Color.FromArgb(35, 255, 255, 255), thickness) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round })
            {
                g.DrawArc(bgPen, arcRect, 180f, 180f);
            }

            Color activeColor = sCfg.GetColor();
            using (var progPen = new Pen(activeColor, thickness) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round })
            {
                float sweep = 180f * norm;
                if (sweep > 0.1f)
                    g.DrawArc(progPen, arcRect, 180f, sweep);
            }

            float pointerAngle = (float)(Math.PI + norm * Math.PI);
            float px = cx + (float)Math.Cos(pointerAngle) * (R - thickness / 2f);
            float py = cy + (float)Math.Sin(pointerAngle) * (R - thickness / 2f);
            using (var needlePen = new Pen(Color.White, 2f))
            {
                g.DrawLine(needlePen, cx, cy, px, py);
            }
            using (var centerDot = new SolidBrush(activeColor))
            {
                g.FillEllipse(centerDot, cx - 4, cy - 4, 8, 8);
            }

            using var valFont = new Font("Segoe UI", 10f, FontStyle.Bold);
            using var valBrush = new SolidBrush(Color.White);
            string valText = $"{curVal:0.#}%";
            SizeF valSz = g.MeasureString(valText, valFont);
            g.DrawString(valText, valFont, valBrush, cx - valSz.Width / 2f, cy - R * 0.55f);
        }

        private void DrawDonutChartStyle(Graphics g, Rectangle plotArea)
        {
            int sCount = _config.Series.Count;
            if (sCount == 0) return;

            float cx = plotArea.Left + plotArea.Width / 2f;
            float cy = plotArea.Top + plotArea.Height / 2f;
            float R = Math.Max(16f, Math.Min(plotArea.Width, plotArea.Height) / 2f - 8f);
            float thickness = Math.Clamp(_config.LineThickness * 2.2f, 8f, 18f);
            RectangleF arcRect = new RectangleF(cx - R + thickness / 2f, cy - R + thickness / 2f, (R - thickness / 2f) * 2, (R - thickness / 2f) * 2);

            float total = 0f;
            float[] vals = new float[sCount];
            for (int i = 0; i < sCount; i++)
            {
                vals[i] = Math.Max(0.1f, HardwareMonitorService.Instance.GetCurrentValue(_config.Series[i].SensorId));
                total += vals[i];
            }
            if (total <= 0f) total = 1f;

            float curAngle = -90f;
            for (int i = 0; i < sCount; i++)
            {
                float sweep = (vals[i] / total) * 360f;
                Color c = _config.Series[i].GetColor();
                using (var pen = new Pen(c, thickness))
                {
                    if (sweep > 0.5f)
                        g.DrawArc(pen, arcRect, curAngle, sweep - 1.5f);
                }
                curAngle += sweep;
            }

            using var font = new Font("Segoe UI", 7.5f, FontStyle.Bold);
            using var brush = new SolidBrush(Color.White);
            string summary = $"{vals[0]:0.#}";
            SizeF sz = g.MeasureString(summary, font);
            g.DrawString(summary, font, brush, cx - sz.Width / 2f, cy - sz.Height / 2f);
        }

        private void DrawCoxcombStyle(Graphics g, Rectangle plotArea)
        {
            int sCount = _config.Series.Count;
            if (sCount == 0) return;

            float cx = plotArea.Left + plotArea.Width / 2f;
            float cy = plotArea.Top + plotArea.Height / 2f;
            float maxR = Math.Max(16f, Math.Min(plotArea.Width, plotArea.Height) / 2f - 6f);
            float sweepAngle = 360f / sCount;
            byte opacity = Math.Clamp((byte)_config.AreaOpacity, (byte)50, (byte)180);

            for (int i = 0; i < sCount; i++)
            {
                var sCfg = _config.Series[i];
                float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                float max = sCfg.MaxValue > 0 ? sCfg.MaxValue : 100f;
                float norm = Math.Clamp(curVal / max, 0.08f, 1f);
                float r = maxR * norm;
                float startAngle = -90f + i * sweepAngle;

                Color c = sCfg.GetColor();
                RectangleF pieRect = new RectangleF(cx - r, cy - r, r * 2, r * 2);

                using (var fillBrush = new SolidBrush(Color.FromArgb(opacity, c)))
                {
                    g.FillPie(fillBrush, pieRect.X, pieRect.Y, pieRect.Width, pieRect.Height, startAngle, sweepAngle - 1f);
                }
                using (var strokePen = new Pen(c, Math.Max(1f, _config.LineThickness * 0.8f)))
                {
                    g.DrawPie(strokePen, pieRect.X, pieRect.Y, pieRect.Width, pieRect.Height, startAngle, sweepAngle - 1f);
                }
            }
        }

        private void DrawCircleProgressStyle(Graphics g, Rectangle plotArea)
        {
            int sCount = _config.Series.Count;
            if (sCount == 0) return;

            float cx = plotArea.Left + plotArea.Width / 2f;
            float cy = plotArea.Top + plotArea.Height / 2f;
            float maxR = Math.Max(10f, Math.Min(plotArea.Width, plotArea.Height) / 2f - 4f);

            float baseStart = _config.GaugeStartAngle;
            float maxSweep = _config.GaugeSweepAngle;
            bool cw = _config.GaugeClockwise;
            bool singleRing = _config.GaugeMode == 1;

            if (sCount == 1 || singleRing)
            {
                float curVal;
                Color activeColor;
                if (singleRing && sCount > 1)
                {
                    float sum = 0f;
                    for (int i = 0; i < sCount; i++) sum += HardwareMonitorService.Instance.GetCurrentValue(_config.Series[i].SensorId);
                    curVal = sum / sCount;
                    activeColor = _config.Series[0].GetColor();
                }
                else
                {
                    var sCfg = _config.Series[0];
                    curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                    float max = sCfg.MaxValue > 0 ? sCfg.MaxValue : 100f;
                    curVal = (curVal / max) * 100f;
                    activeColor = sCfg.GetColor();
                }

                float normalized = Math.Clamp(curVal / 100f, 0f, 1f);
                float sweepAngle = maxSweep * normalized;
                if (!cw) sweepAngle = -sweepAngle;

                float thickness = Math.Clamp(_config.LineThickness * 2f, 4f, 12f);
                RectangleF arcRect = new RectangleF(cx - maxR + thickness, cy - maxR + thickness, (maxR - thickness) * 2, (maxR - thickness) * 2);

                using (var bgPen = new Pen(Color.FromArgb(40, 255, 255, 255), thickness))
                {
                    g.DrawArc(bgPen, arcRect, baseStart, cw ? maxSweep : -maxSweep);
                }

                using (var arcPen = new Pen(activeColor, thickness) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round })
                {
                    if (Math.Abs(sweepAngle) > 0.1f)
                        g.DrawArc(arcPen, arcRect, baseStart, sweepAngle);
                }

                string txt = $"{(int)Math.Round(curVal)}%";
                using var font = new Font("Segoe UI", Math.Max(7.5f, maxR * 0.38f), FontStyle.Bold);
                SizeF sz = g.MeasureString(txt, font);
                using var txtBrush = new SolidBrush(Color.White);
                g.DrawString(txt, font, txtBrush, cx - sz.Width / 2f, cy - sz.Height / 2f);
            }
            else if (sCount <= 4)
            {
                float ringThickness = Math.Clamp(maxR / (sCount * 2f), 3f, 7f);
                float gap = ringThickness * _config.GaugeSpaceFraction;

                for (int sIdx = 0; sIdx < sCount; sIdx++)
                {
                    var sCfg = _config.Series[sIdx];
                    float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                    float normalized = Math.Clamp(curVal / 100f, 0f, 1f);
                    float sweep = maxSweep * normalized;
                    if (!cw) sweep = -sweep;

                    float r = maxR - (sIdx * (ringThickness + gap)) - ringThickness;
                    if (r <= 3f) break;

                    RectangleF arcRect = new RectangleF(cx - r, cy - r, r * 2, r * 2);

                    using (var bgPen = new Pen(Color.FromArgb(30, 255, 255, 255), ringThickness))
                    {
                        g.DrawArc(bgPen, arcRect, baseStart, cw ? maxSweep : -maxSweep);
                    }

                    Color color = sCfg.GetColor();
                    using (var ringPen = new Pen(color, ringThickness) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round })
                    {
                        if (Math.Abs(sweep) > 0.1f)
                            g.DrawArc(ringPen, arcRect, baseStart, sweep);
                    }
                }
            }
            else
            {
                float innerR = maxR * 0.45f;
                float outerR = maxR - 2f;
                float anglePerSensor = 360f / sCount;

                for (int sIdx = 0; sIdx < sCount; sIdx++)
                {
                    var sCfg = _config.Series[sIdx];
                    float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                    float normalized = Math.Clamp(curVal / 100f, 0f, 1f);

                    float angDeg = (sIdx * anglePerSensor) - 90f;
                    float angRad = (float)(angDeg * Math.PI / 180f);

                    float pOuter = innerR + (outerR - innerR) * normalized;

                    float x1 = cx + (float)Math.Cos(angRad) * innerR;
                    float y1 = cy + (float)Math.Sin(angRad) * innerR;
                    float x2 = cx + (float)Math.Cos(angRad) * pOuter;
                    float y2 = cy + (float)Math.Sin(angRad) * pOuter;

                    float xBg = cx + (float)Math.Cos(angRad) * outerR;
                    float yBg = cy + (float)Math.Sin(angRad) * outerR;
                    using (var bgPen = new Pen(Color.FromArgb(30, 255, 255, 255), Math.Max(1.5f, _config.LineThickness)))
                    {
                        g.DrawLine(bgPen, x1, y1, xBg, yBg);
                    }

                    Color color = sCfg.GetColor();
                    using (var linePen = new Pen(color, Math.Max(2f, _config.LineThickness)) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round })
                    {
                        g.DrawLine(linePen, x1, y1, x2, y2);
                    }
                }

                using (var centerPen = new Pen(Color.FromArgb(50, 255, 255, 255), 1f))
                {
                    g.DrawEllipse(centerPen, cx - innerR, cy - innerR, innerR * 2, innerR * 2);
                }
            }
        }

        private void DrawLinearProgressStyle(Graphics g, Rectangle plotArea)
        {
            int sCount = _config.Series.Count;
            if (sCount == 0) return;

            bool isStacked = _config.BarLayoutMode == 2 && sCount > 1;
            bool isAverageOnly = _config.BarLayoutMode == 1 && sCount > 1;

            if (isStacked)
            {
                float total = 0f;
                float[] vals = new float[sCount];
                for (int i = 0; i < sCount; i++)
                {
                    vals[i] = Math.Max(0f, HardwareMonitorService.Instance.GetCurrentValue(_config.Series[i].SensorId));
                    total += vals[i];
                }
                if (total <= 0f) total = 1f;

                float stackedBarH = Math.Min(32f, plotArea.Height - 12f);
                float barY = plotArea.Top + (plotArea.Height - stackedBarH) / 2f;
                float curX = plotArea.Left;
                float totalW = plotArea.Width;

                using (var bgBrush = new SolidBrush(Color.FromArgb(35, 255, 255, 255)))
                {
                    if (_config.BarRoundedCorners)
                        FillRoundedRect(g, bgBrush, plotArea.Left, barY, totalW, stackedBarH, 4f);
                    else
                        g.FillRectangle(bgBrush, plotArea.Left, barY, totalW, stackedBarH);
                }

                for (int i = 0; i < sCount; i++)
                {
                    float segW = (vals[i] / total) * totalW;
                    if (segW > 1f)
                    {
                        Color c = _config.Series[i].GetColor();
                        using var brush = new SolidBrush(Color.FromArgb(220, c));
                        g.FillRectangle(brush, curX, barY, segW, stackedBarH);
                        curX += segW;
                    }
                }
                return;
            }

            int count = isAverageOnly ? 1 : sCount;
            float rowH = (float)plotArea.Height / count;
            float barH = Math.Clamp(rowH - 6f, 6f, 26f);

            for (int i = 0; i < count; i++)
            {
                float curVal;
                Color sColor;
                string labelText;

                if (isAverageOnly)
                {
                    float sum = 0f;
                    for (int s = 0; s < sCount; s++) sum += HardwareMonitorService.Instance.GetCurrentValue(_config.Series[s].SensorId);
                    curVal = sum / sCount;
                    sColor = _config.Series[0].GetColor();
                    labelText = $"Média: {curVal:0.#}%";
                }
                else
                {
                    var sCfg = _config.Series[i];
                    curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                    sColor = sCfg.GetColor();
                    string cName = DesktopHudWidgetForm.GetCompactSeriesLabel(sCfg.Label, sCfg.SensorId);
                    labelText = $"{cName}: {curVal:0.#}%";
                }

                float normalized = Math.Clamp(curVal / 100f, 0f, 1f);
                float y = plotArea.Top + (i * rowH) + (rowH - barH) / 2f;
                float w = plotArea.Width;

                using (var bgBrush = new SolidBrush(Color.FromArgb(30, 255, 255, 255)))
                {
                    if (_config.BarRoundedCorners)
                        FillRoundedRect(g, bgBrush, plotArea.Left, y, w, barH, 4f);
                    else
                        g.FillRectangle(bgBrush, plotArea.Left, y, w, barH);
                }

                float fillW = w * normalized;
                if (fillW > 2f)
                {
                    RectangleF fillRect = new RectangleF(plotArea.Left, y, fillW, barH);
                    Color col1 = Color.FromArgb(235, sColor);
                    Color col2 = Color.FromArgb(170, sColor);
                    using var gradBrush = new System.Drawing.Drawing2D.LinearGradientBrush(fillRect, col1, col2, System.Drawing.Drawing2D.LinearGradientMode.Horizontal);
                    if (_config.BarRoundedCorners)
                        FillRoundedRect(g, gradBrush, plotArea.Left, y, fillW, barH, 4f);
                    else
                        g.FillRectangle(gradBrush, plotArea.Left, y, fillW, barH);
                }

                if (_config.BarShowMarkers)
                {
                    using var markPen = new Pen(Color.FromArgb(60, 255, 255, 255), 1f) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dot };
                    g.DrawLine(markPen, plotArea.Left + w * 0.25f, y, plotArea.Left + w * 0.25f, y + barH);
                    g.DrawLine(markPen, plotArea.Left + w * 0.50f, y, plotArea.Left + w * 0.50f, y + barH);
                    g.DrawLine(markPen, plotArea.Left + w * 0.75f, y, plotArea.Left + w * 0.75f, y + barH);
                }

                if (_config.BarShowInnerValues && barH >= 11f)
                {
                    using var valFont = new Font("Segoe UI", Math.Clamp(barH * 0.55f, 6.5f, 8.5f), FontStyle.Bold);
                    using var valBrush = new SolidBrush(Color.White);
                    g.DrawString(labelText, valFont, valBrush, plotArea.Left + 6, y + (barH - valFont.Height) / 2f);
                }
            }
        }

        private void DrawVerticalProgressStyle(Graphics g, Rectangle plotArea)
        {
            int sCount = _config.Series.Count;
            if (sCount == 0) return;

            float slotW = (float)plotArea.Width / sCount;
            float colW = Math.Clamp(slotW - 4f, 4f, 36f);
            int segments = _config.BarSegments > 0 ? _config.BarSegments : 0;

            for (int sIdx = 0; sIdx < sCount; sIdx++)
            {
                var sCfg = _config.Series[sIdx];
                float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                float max = sCfg.MaxValue > 0 ? sCfg.MaxValue : 100f;
                float norm = Math.Clamp(curVal / max, 0f, 1f);
                Color sColor = sCfg.GetColor();
                float x = plotArea.Left + (sIdx * slotW) + (slotW - colW) / 2f;

                if (segments > 0)
                {
                    int activeCount = (int)Math.Round(norm * segments);
                    float blockH = ((float)plotArea.Height / segments) - 2f;
                    for (int b = 0; b < segments; b++)
                    {
                        float by = plotArea.Bottom - ((b + 1) * (blockH + 2f));
                        bool active = b < activeCount;
                        using var brush = new SolidBrush(active ? Color.FromArgb(230, sColor) : Color.FromArgb(25, 255, 255, 255));
                        g.FillRectangle(brush, x, by, colW, blockH);
                    }
                }
                else
                {
                    float colH = norm * (plotArea.Height - 4);
                    float cy = plotArea.Bottom - colH;

                    using (var bgBrush = new SolidBrush(Color.FromArgb(25, 255, 255, 255)))
                    {
                        g.FillRectangle(bgBrush, x, plotArea.Top, colW, plotArea.Height);
                    }

                    if (colH > 2f)
                    {
                        RectangleF colRect = new RectangleF(x, cy, colW, colH);
                        Color c1 = Color.FromArgb(240, sColor);
                        Color c2 = Color.FromArgb(160, sColor);
                        using var colBrush = new System.Drawing.Drawing2D.LinearGradientBrush(colRect, c1, c2, System.Drawing.Drawing2D.LinearGradientMode.Vertical);
                        if (_config.BarRoundedCorners)
                            FillRoundedRect(g, colBrush, x, cy, colW, colH, 3f);
                        else
                            g.FillRectangle(colBrush, x, cy, colW, colH);
                    }
                }

                if (_config.BarShowPeakHold)
                {
                    float peakY = plotArea.Bottom - (norm * (plotArea.Height - 6)) - 3f;
                    using var peakPen = new Pen(Color.White, 1.5f);
                    g.DrawLine(peakPen, x - 1, peakY, x + colW + 1, peakY);
                }
            }
        }

        private void DrawArcGauge240Style(Graphics g, Rectangle plotArea)
        {
            int sCount = _config.Series.Count;
            if (sCount == 0) return;

            var sCfg = _config.Series[0];
            float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
            float max = sCfg.MaxValue > 0 ? sCfg.MaxValue : 100f;
            float norm = Math.Clamp(curVal / max, 0f, 1f);

            float cx = plotArea.Left + plotArea.Width / 2f;
            float cy = plotArea.Top + plotArea.Height / 2f + 4f;
            float R = Math.Max(18f, Math.Min(plotArea.Width, plotArea.Height) / 2f - 8f);
            float thickness = Math.Clamp(_config.LineThickness * 2.2f, 5f, 14f);
            RectangleF arcRect = new RectangleF(cx - R, cy - R, R * 2, R * 2);

            float startAngle = 150f;
            float totalSweep = 240f;

            using (var bgPen = new Pen(Color.FromArgb(35, 255, 255, 255), thickness) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round })
            {
                g.DrawArc(bgPen, arcRect, startAngle, totalSweep);
            }

            Color sColor = sCfg.GetColor();
            float activeSweep = totalSweep * norm;
            if (activeSweep > 0.5f)
            {
                using var progPen = new Pen(sColor, thickness) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round };
                g.DrawArc(progPen, arcRect, startAngle, activeSweep);
            }

            if (_config.GaugeShowTicks)
            {
                using var tickPen = new Pen(Color.FromArgb(160, 200, 220, 240), 1f);
                for (int t = 0; t <= 4; t++)
                {
                    float tAngle = (startAngle + t * (totalSweep / 4f)) * (float)Math.PI / 180f;
                    float tx1 = cx + (float)Math.Cos(tAngle) * (R + thickness / 2f + 1f);
                    float ty1 = cy + (float)Math.Sin(tAngle) * (R + thickness / 2f + 1f);
                    float tx2 = cx + (float)Math.Cos(tAngle) * (R + thickness / 2f + 4f);
                    float ty2 = cy + (float)Math.Sin(tAngle) * (R + thickness / 2f + 4f);
                    g.DrawLine(tickPen, tx1, ty1, tx2, ty2);
                }
            }

            if (_config.GaugeShowNeedle)
            {
                float needleAngle = (startAngle + activeSweep) * (float)Math.PI / 180f;
                float nx = cx + (float)Math.Cos(needleAngle) * (R - thickness / 2f);
                float ny = cy + (float)Math.Sin(needleAngle) * (R - thickness / 2f);
                using var needlePen = new Pen(Color.White, 2f);
                g.DrawLine(needlePen, cx, cy, nx, ny);

                using var hubBrush = new SolidBrush(sColor);
                g.FillEllipse(hubBrush, cx - 3.5f, cy - 3.5f, 7f, 7f);
            }

            using var font = new Font("Segoe UI", Math.Max(8f, R * 0.42f), FontStyle.Bold);
            using var brush = new SolidBrush(Color.White);
            string txt = $"{curVal:0.#}%";
            SizeF sz = g.MeasureString(txt, font);
            g.DrawString(txt, font, brush, cx - sz.Width / 2f, cy - sz.Height / 2f);
        }

        private void DrawFullCircularGaugeStyle(Graphics g, Rectangle plotArea)
        {
            int sCount = _config.Series.Count;
            if (sCount == 0) return;

            var sCfg = _config.Series[0];
            float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
            float max = sCfg.MaxValue > 0 ? sCfg.MaxValue : 100f;
            float norm = Math.Clamp(curVal / max, 0f, 1f);

            float cx = plotArea.Left + plotArea.Width / 2f;
            float cy = plotArea.Top + plotArea.Height / 2f;
            float R = Math.Max(18f, Math.Min(plotArea.Width, plotArea.Height) / 2f - 6f);
            float thickness = Math.Clamp(_config.LineThickness * 2f, 4f, 10f);
            RectangleF arcRect = new RectangleF(cx - R, cy - R, R * 2, R * 2);

            float startAngle = 135f;
            float totalSweep = 270f;

            using (var dialPen = new Pen(Color.FromArgb(40, 255, 255, 255), 1f))
            {
                g.DrawEllipse(dialPen, arcRect);
            }

            using (var bgPen = new Pen(Color.FromArgb(30, 255, 255, 255), thickness) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round })
            {
                g.DrawArc(bgPen, arcRect, startAngle, totalSweep);
            }

            Color sColor = sCfg.GetColor();
            float activeSweep = totalSweep * norm;
            if (activeSweep > 0.5f)
            {
                using var progPen = new Pen(sColor, thickness) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round };
                g.DrawArc(progPen, arcRect, startAngle, activeSweep);
            }

            if (_config.GaugeShowNeedle)
            {
                float needleAngle = (startAngle + activeSweep) * (float)Math.PI / 180f;
                float nx = cx + (float)Math.Cos(needleAngle) * (R - 4f);
                float ny = cy + (float)Math.Sin(needleAngle) * (R - 4f);
                using var needlePen = new Pen(Color.FromArgb(240, 240, 240), 1.6f);
                g.DrawLine(needlePen, cx, cy, nx, ny);

                using var hubBrush = new SolidBrush(Color.White);
                using var hubInner = new SolidBrush(sColor);
                g.FillEllipse(hubBrush, cx - 4, cy - 4, 8, 8);
                g.FillEllipse(hubInner, cx - 2, cy - 2, 4, 4);
            }

            using var font = new Font("Segoe UI", Math.Max(7.5f, R * 0.35f), FontStyle.Bold);
            using var brush = new SolidBrush(Color.White);
            string txt = $"{curVal:0.#}%";
            SizeF sz = g.MeasureString(txt, font);
            g.DrawString(txt, font, brush, cx - sz.Width / 2f, cy + R * 0.28f);
        }

        private void DrawLollipopStyle(Graphics g, Rectangle plotArea)
        {
            int sCount = _config.Series.Count;
            if (sCount == 0) return;

            bool isHorizontal = _config.LollipopOrientation == 1;
            float markerSize = Math.Clamp(_config.LollipopMarkerSize, 4, 14);

            if (isHorizontal)
            {
                float slotH = (float)plotArea.Height / sCount;
                for (int i = 0; i < sCount; i++)
                {
                    var sCfg = _config.Series[i];
                    float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                    float max = sCfg.MaxValue > 0 ? sCfg.MaxValue : 100f;
                    float norm = Math.Clamp(curVal / max, 0f, 1f);
                    Color sColor = sCfg.GetColor();

                    float y = plotArea.Top + (i * slotH) + (slotH / 2f);
                    float x = plotArea.Left + norm * (plotArea.Width - markerSize - 2);

                    using (var stemPen = new Pen(Color.FromArgb(180, sColor), Math.Max(1.2f, _config.LineThickness)))
                    {
                        g.DrawLine(stemPen, plotArea.Left, y, x, y);
                    }

                    if (_config.LollipopGlowingMarker)
                    {
                        using var glowBrush = new SolidBrush(Color.FromArgb(60, sColor));
                        g.FillEllipse(glowBrush, x - markerSize * 0.8f, y - markerSize * 0.8f, markerSize * 1.6f, markerSize * 1.6f);
                    }
                    using (var discBrush = new SolidBrush(sColor))
                    using (var discCenter = new SolidBrush(Color.White))
                    {
                        g.FillEllipse(discBrush, x - markerSize / 2f, y - markerSize / 2f, markerSize, markerSize);
                        g.FillEllipse(discCenter, x - markerSize / 4f, y - markerSize / 4f, markerSize / 2f, markerSize / 2f);
                    }
                }
            }
            else
            {
                float slotW = (float)plotArea.Width / sCount;
                for (int i = 0; i < sCount; i++)
                {
                    var sCfg = _config.Series[i];
                    float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                    float max = sCfg.MaxValue > 0 ? sCfg.MaxValue : 100f;
                    float norm = Math.Clamp(curVal / max, 0f, 1f);
                    Color sColor = sCfg.GetColor();

                    float x = plotArea.Left + (i * slotW) + (slotW / 2f);
                    float y = plotArea.Bottom - norm * (plotArea.Height - markerSize - 2);

                    using (var stemPen = new Pen(Color.FromArgb(180, sColor), Math.Max(1.2f, _config.LineThickness)))
                    {
                        g.DrawLine(stemPen, x, plotArea.Bottom, x, y);
                    }

                    if (_config.LollipopGlowingMarker)
                    {
                        using var glowBrush = new SolidBrush(Color.FromArgb(60, sColor));
                        g.FillEllipse(glowBrush, x - markerSize * 0.8f, y - markerSize * 0.8f, markerSize * 1.6f, markerSize * 1.6f);
                    }
                    using (var discBrush = new SolidBrush(sColor))
                    using (var discCenter = new SolidBrush(Color.White))
                    {
                        g.FillEllipse(discBrush, x - markerSize / 2f, y - markerSize / 2f, markerSize, markerSize);
                        g.FillEllipse(discCenter, x - markerSize / 4f, y - markerSize / 4f, markerSize / 2f, markerSize / 2f);
                    }
                }
            }
        }

        private void DrawPieChartStyle(Graphics g, Rectangle plotArea)
        {
            int sCount = _config.Series.Count;
            if (sCount == 0) return;

            float cx = plotArea.Left + plotArea.Width / 2f;
            float cy = plotArea.Top + plotArea.Height / 2f;
            float R = Math.Max(16f, Math.Min(plotArea.Width, plotArea.Height) / 2f - 6f);
            RectangleF pieRect = new RectangleF(cx - R, cy - R, R * 2, R * 2);

            float total = 0f;
            float[] vals = new float[sCount];
            for (int i = 0; i < sCount; i++)
            {
                vals[i] = Math.Max(0.1f, HardwareMonitorService.Instance.GetCurrentValue(_config.Series[i].SensorId));
                total += vals[i];
            }
            if (total <= 0f) total = 1f;

            float curAngle = _config.PieRotationAngle - 90f;
            for (int i = 0; i < sCount; i++)
            {
                float sweep = (vals[i] / total) * 360f;
                Color c = _config.Series[i].GetColor();
                using (var fillBrush = new SolidBrush(Color.FromArgb(200, c)))
                using (var borderPen = new Pen(Color.FromArgb(40, 40, 40), 1.5f))
                {
                    if (sweep > 0.5f)
                    {
                        g.FillPie(fillBrush, pieRect.X, pieRect.Y, pieRect.Width, pieRect.Height, curAngle, sweep);
                        g.DrawPie(borderPen, pieRect.X, pieRect.Y, pieRect.Width, pieRect.Height, curAngle, sweep);
                    }
                }
                curAngle += sweep;
            }

            if (_config.DonutHoleFraction > 0.05f)
            {
                float holeR = R * Math.Clamp(_config.DonutHoleFraction, 0.1f, 0.85f);
                using var holeBrush = new SolidBrush(Color.FromArgb(18, 18, 22));
                g.FillEllipse(holeBrush, cx - holeR, cy - holeR, holeR * 2, holeR * 2);
            }
        }

        private void DrawWaveformStyle(Graphics g, Rectangle plotArea, int historyCount, float xStep)
        {
            int sCount = _config.Series.Count;
            if (sCount == 0) return;

            float midY = plotArea.Top + plotArea.Height / 2f;
            float maxAmp = (plotArea.Height / 2f) - 4f;

            using (var centerPen = new Pen(Color.FromArgb(30, 255, 255, 255), 1f) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dot })
            {
                g.DrawLine(centerPen, plotArea.Left, midY, plotArea.Right, midY);
            }

            for (int sIdx = 0; sIdx < sCount; sIdx++)
            {
                var sCfg = _config.Series[sIdx];
                float[] history = HardwareMonitorService.Instance.GetHistory(sCfg.SensorId, historyCount);
                if (history.Length < 2) continue;

                Color baseColor = sCfg.GetColor();
                PointF[] topPoints = new PointF[history.Length];
                PointF[] botPoints = new PointF[history.Length];

                for (int i = 0; i < history.Length; i++)
                {
                    int pointIndex = _config.IsReversed ? (history.Length - 1 - i) : i;
                    float val = Math.Clamp(history[pointIndex], 0f, 100f);
                    float norm = val / 100f;
                    float amp = norm * maxAmp;
                    float px = plotArea.Left + (i * xStep);
                    topPoints[i] = new PointF(px, midY - amp);
                    botPoints[i] = new PointF(px, midY + amp);
                }

                using (var wavePath = new System.Drawing.Drawing2D.GraphicsPath())
                {
                    wavePath.AddCurve(topPoints, 0.3f);
                    for (int b = botPoints.Length - 1; b >= 0; b--)
                    {
                        wavePath.AddLine(topPoints[b].X, botPoints[b].Y, topPoints[b].X, botPoints[b].Y);
                    }
                    wavePath.CloseFigure();

                    using var fillBrush = new SolidBrush(Color.FromArgb(Math.Clamp((int)_config.AreaOpacity, 20, 160), baseColor));
                    g.FillPath(fillBrush, wavePath);
                }

                using (var pen = new Pen(baseColor, Math.Max(1.2f, _config.LineThickness)))
                {
                    g.DrawCurve(pen, topPoints, 0.3f);
                    g.DrawCurve(pen, botPoints, 0.3f);
                }
            }
        }

        private static void FillRoundedRect(Graphics g, Brush brush, float x, float y, float w, float h, float r)
        {
            if (w <= 0 || h <= 0) return;
            r = Math.Min(r, Math.Min(w / 2f, h / 2f));
            using var path = new System.Drawing.Drawing2D.GraphicsPath();
            path.AddArc(x, y, r * 2, r * 2, 180, 90);
            path.AddArc(x + w - r * 2, y, r * 2, r * 2, 270, 90);
            path.AddArc(x + w - r * 2, y + h - r * 2, r * 2, r * 2, 0, 90);
            path.AddArc(x, y + h - r * 2, r * 2, r * 2, 90, 90);
            path.CloseFigure();
            g.FillPath(brush, path);
        }

        private string BuildSeriesPreviewText(HudSeriesConfig sCfg)
        {
            float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
            string compactLabel = DesktopHudWidgetForm.GetCompactSeriesLabel(sCfg.Label, sCfg.SensorId);
            string txt = "";
            if (_config.ShowLabels) txt += compactLabel;
            if (_config.ShowLabels && _config.ShowValues) txt += txt.EndsWith(":") ? " " : ": ";
            if (_config.ShowValues)
            {
                txt += $"{curVal:0.#}";
                if (sCfg.MaxValue == 100f) txt += "%";
            }
            return txt;
        }

        private int MeasureHorizontalLinesPreview(Graphics g, Font font, int maxW)
        {
            int lines = 1;
            int curX = 6;
            if (_config.ShowTitle && !string.IsNullOrWhiteSpace(_config.Title))
            {
                curX += (int)g.MeasureString(_config.Title, font).Width + 8;
            }
            for (int i = 0; i < _config.Series.Count; i++)
            {
                string txt = BuildSeriesPreviewText(_config.Series[i]);
                int itemW = (int)g.MeasureString(txt, font).Width + (_config.ShowLegendBoxes ? 10 : 0) + 6;
                if (curX + itemW > maxW - 6 && curX > 6)
                {
                    lines++;
                    curX = 6 + itemW;
                }
                else
                {
                    curX += itemW;
                }
            }
            return lines;
        }

        private (Rectangle plotArea, Rectangle legendArea) CalculatePreviewLayout(Graphics g, Font font, int w, int h)
        {
            bool hasTitleInLegend = _config.ShowTitle && _config.TitlePosition == 8 && !string.IsNullOrWhiteSpace(_config.Title);
            bool hasHeader = hasTitleInLegend || _config.ShowLabels || _config.ShowLegendBoxes || _config.ShowValues;

            int topOffset = 4;
            int bottomOffset = 4;
            if (_config.ShowTitle && !string.IsNullOrWhiteSpace(_config.Title) && _config.TitlePosition != 8)
            {
                if (_config.TitlePosition is 0 or 1 or 2) topOffset = 20;
                else if (_config.TitlePosition is 5 or 6 or 7) bottomOffset = 20;
            }

            int usableH = Math.Max(20, h - topOffset - bottomOffset);

            if (!hasHeader)
            {
                return (new Rectangle(6, topOffset, w - 12, usableH), Rectangle.Empty);
            }

            if (_config.LegendPosition == 1) // Esquerda (Vertical, lista)
            {
                int maxW = 40;
                if (hasTitleInLegend)
                    maxW = Math.Max(maxW, (int)g.MeasureString(_config.Title, font).Width);

                for (int i = 0; i < _config.Series.Count; i++)
                {
                    string txt = BuildSeriesPreviewText(_config.Series[i]);
                    int itemW = (int)g.MeasureString(txt, font).Width + (_config.ShowLegendBoxes ? 12 : 2);
                    if (itemW > maxW) maxW = itemW;
                }
                int colW = Math.Clamp(maxW + 10, 60, Math.Max(70, (int)(w * 0.45f)));
                Rectangle plot = new Rectangle(colW + 6, topOffset, Math.Max(20, w - colW - 12), usableH);
                Rectangle leg = new Rectangle(6, topOffset, colW - 4, usableH);
                return (plot, leg);
            }
            else if (_config.LegendPosition == 2) // Direita (Vertical, lista)
            {
                int maxW = 40;
                if (hasTitleInLegend)
                    maxW = Math.Max(maxW, (int)g.MeasureString(_config.Title, font).Width);

                for (int i = 0; i < _config.Series.Count; i++)
                {
                    string txt = BuildSeriesPreviewText(_config.Series[i]);
                    int itemW = (int)g.MeasureString(txt, font).Width + (_config.ShowLegendBoxes ? 12 : 2);
                    if (itemW > maxW) maxW = itemW;
                }
                int colW = Math.Clamp(maxW + 10, 60, Math.Max(70, (int)(w * 0.45f)));
                Rectangle plot = new Rectangle(6, topOffset, Math.Max(20, w - colW - 12), usableH);
                Rectangle leg = new Rectangle(w - colW + 2, topOffset, colW - 4, usableH);
                return (plot, leg);
            }
            else if (_config.LegendPosition == 3) // Inferior (Horizontal)
            {
                int footerH = 20;
                if (_config.LegendWrap)
                {
                    int lines = MeasureHorizontalLinesPreview(g, font, w);
                    footerH = Math.Min(usableH / 2, lines * 18 + 2);
                }
                Rectangle plot = new Rectangle(6, topOffset, w - 12, Math.Max(20, usableH - footerH - 4));
                Rectangle leg = new Rectangle(6, topOffset + usableH - footerH, w - 12, footerH);
                return (plot, leg);
            }
            else // 0 = Topo (Horizontal)
            {
                int headerH = 20;
                if (_config.LegendWrap)
                {
                    int lines = MeasureHorizontalLinesPreview(g, font, w);
                    headerH = Math.Min(usableH / 2, lines * 18 + 2);
                }
                Rectangle plot = new Rectangle(6, topOffset + headerH, w - 12, Math.Max(20, usableH - headerH - 4));
                Rectangle leg = new Rectangle(6, topOffset, w - 12, headerH);
                return (plot, leg);
            }
        }

        private void DrawIndependentTitlePreview(Graphics g, Font font, int w, int h)
        {
            if (_config == null || !_config.ShowTitle || string.IsNullOrWhiteSpace(_config.Title) || _config.TitlePosition == 8)
                return;

            using var titleBrush = new SolidBrush(ApplyPreviewTextGlow(_config.GetTitleColor()));
            SizeF sz = g.MeasureString(_config.Title, font);

            float tx = 6;
            float ty = 4;

            switch (_config.TitlePosition)
            {
                case 0: tx = 6; ty = 4; break;
                case 1: tx = Math.Max(4, (w - sz.Width) / 2f); ty = 4; break;
                case 2: tx = Math.Max(4, w - sz.Width - 6); ty = 4; break;
                case 3: tx = 6; ty = Math.Max(4, (h - sz.Height) / 2f); break;
                case 4: tx = Math.Max(4, w - sz.Width - 6); ty = Math.Max(4, (h - sz.Height) / 2f); break;
                case 5: tx = 6; ty = Math.Max(4, h - sz.Height - 4); break;
                case 6: tx = Math.Max(4, (w - sz.Width) / 2f); ty = Math.Max(4, h - sz.Height - 4); break;
                case 7: tx = Math.Max(4, w - sz.Width - 6); ty = Math.Max(4, h - sz.Height - 4); break;
            }

            g.DrawString(_config.Title, font, titleBrush, tx, ty);
        }

        private void DrawLegendPreview(Graphics g, Rectangle legendArea, Font font)
        {
            if (_config == null) return;
            bool isVertical = _config.LegendPosition is 1 or 2;
            using var bTitle = new SolidBrush(ApplyPreviewTextGlow(_config.GetTitleColor()));

            if (isVertical)
            {
                int curY = legendArea.Top;
                bool hasTitleInLegend = _config.ShowTitle && _config.TitlePosition == 8 && !string.IsNullOrWhiteSpace(_config.Title);
                if (hasTitleInLegend)
                {
                    g.DrawString(_config.Title, font, bTitle, legendArea.Left, curY);
                    curY += 16;

                    if (_config.TextShowDividers)
                    {
                        using var divPen = new Pen(_config.GetDividerColor(), 1f);
                        g.DrawLine(divPen, legendArea.Left, curY, legendArea.Right - 2, curY);
                        curY += 4;
                    }
                }

                int sCount = _config.Series.Count;
                if (sCount > 0)
                {
                    // Distribuição vertical uniforme / justificada do topo à base da moldura
                    int availableH = Math.Max(0, legendArea.Bottom - curY - 14);
                    float step = sCount > 1 ? (float)availableH / (sCount - 1) : 0f;
                    if (step < 16f) step = 16f;

                    for (int sIdx = 0; sIdx < sCount; sIdx++)
                    {
                        float itemY = sCount > 1 ? (curY + (sIdx * step)) : curY;
                        if (itemY + 12 > legendArea.Bottom) break;

                        var sCfg = _config.Series[sIdx];
                        int textX = legendArea.Left;

                        if (_config.ShowLegendBoxes)
                        {
                            using var bBox = new SolidBrush(sCfg.GetColor());
                            g.FillRectangle(bBox, legendArea.Left + 2, (int)itemY + 3, 6, 6);
                            textX += 12;
                        }

                        string txt = BuildSeriesPreviewText(sCfg);
                        if (!string.IsNullOrEmpty(txt))
                        {
                            g.DrawString(txt, font, bTitle, textX, (int)itemY);
                        }
                    }
                }
            }
            else
            {
                int curX = legendArea.Left;
                int curY = legendArea.Top;

                bool hasTitleInLegend = _config.ShowTitle && _config.TitlePosition == 8 && !string.IsNullOrWhiteSpace(_config.Title);
                if (hasTitleInLegend)
                {
                    g.DrawString(_config.Title, font, bTitle, curX, curY);
                    curX += (int)g.MeasureString(_config.Title, font).Width + 8;
                }

                for (int sIdx = 0; sIdx < _config.Series.Count; sIdx++)
                {
                    var sCfg = _config.Series[sIdx];
                    string txt = BuildSeriesPreviewText(sCfg);
                    int textW = (int)g.MeasureString(txt, font).Width;
                    int itemW = textW + (_config.ShowLegendBoxes ? 10 : 0) + 6;

                    if (_config.LegendWrap && curX + itemW > legendArea.Right && curX > legendArea.Left)
                    {
                        curX = legendArea.Left;
                        curY += 18;
                        if (curY + 14 > legendArea.Bottom) break;
                    }

                    if (_config.ShowLegendBoxes)
                    {
                        using var bBox = new SolidBrush(sCfg.GetColor());
                        g.FillRectangle(bBox, curX, curY + 4, 6, 6);
                        curX += 8;
                    }

                    if (!string.IsNullOrEmpty(txt))
                    {
                        g.DrawString(txt, font, bTitle, curX, curY);
                        curX += textW + 6;
                    }
                }
            }
        }

        private void DrawDateTimeDigitalPreview(Graphics g, int w, int h)
        {
            if (_config == null) return;
            if (_config.FilledArea && _config.AreaOpacity > 0)
            {
                using var bgBrush = new SolidBrush(Color.FromArgb(_config.AreaOpacity, 16, 20, 26));
                g.FillRectangle(bgBrush, 0, 0, w, h);
            }

            DateTime now = DateTime.Now;
            var ci = new System.Globalization.CultureInfo("pt-BR");

            bool showTime = _config.DateTimeShowTime;
            bool showDay = _config.DateTimeShowDayOfWeek;
            bool showDate = _config.DateTimeShowDate;
            if (!showTime && !showDay && !showDate)
            {
                showTime = true;
                showDay = true;
                showDate = true;
            }

            string dayOfWeekStr = char.ToUpper(now.ToString("dddd", ci)[0]) + now.ToString("dddd", ci).Substring(1);
            string dateStr = now.ToString("dd 'de' MMMM 'de' yyyy", ci);

            Color primeColor = _config.Series.Count > 0 ? _config.Series[0].GetColor() : Color.FromArgb(0, 255, 204);
            using var timeBrush = new SolidBrush(ApplyPreviewTextGlow(primeColor));
            using var titleBrush = new SolidBrush(ApplyPreviewTextGlow(_config.GetTitleColor()));
            using var subtitleBrush = new SolidBrush(ApplyPreviewTextGlow(Color.FromArgb(200, 255, 255, 255)));

            string fontFam = string.IsNullOrWhiteSpace(_config.DateTimeFontFamily) ? "Segoe UI" : _config.DateTimeFontFamily;

            FontStyle baseStyle = FontStyle.Regular;
            if (_config.DateTimeFontBold) baseStyle |= FontStyle.Bold;
            if (_config.DateTimeFontItalic) baseStyle |= FontStyle.Italic;
            if (_config.DateTimeFontUnderline) baseStyle |= FontStyle.Underline;
            if (_config.DateTimeFontStrikeout) baseStyle |= FontStyle.Strikeout;

            int spacing = Math.Max(0, _config.DateTimeLineSpacing);
            int align = Math.Clamp(_config.DateTimeTextAlign, 0, 2); // 0 = Centro, 1 = Esquerda, 2 = Direita

            var rawItems = new List<(string text, int type)>();

            if (showTime)
            {
                if (_config.DateTimeStackHourMinute)
                {
                    string hourStr = now.ToString(_config.DateTime24HourFormat ? "HH" : "hh", ci);
                    string minStr = _config.DateTimeShowSeconds ? now.ToString("mm:ss") : now.ToString("mm");
                    if (!_config.DateTime24HourFormat) minStr += " " + now.ToString("tt", ci);
                    rawItems.Add((hourStr, 0));
                    rawItems.Add((minStr, 0));
                }
                else
                {
                    string timeFormat = _config.DateTime24HourFormat 
                        ? (_config.DateTimeShowSeconds ? "HH:mm:ss" : "HH:mm") 
                        : (_config.DateTimeShowSeconds ? "hh:mm:ss tt" : "hh:mm tt");
                    string timeStr = now.ToString(timeFormat, ci);
                    rawItems.Add((timeStr, 0));
                }
            }

            if (showDay)
            {
                rawItems.Add((dayOfWeekStr, 1));
            }

            if (showDate)
            {
                rawItems.Add((dateStr, 2));
            }

            if (_config.DateTimeForceUpperCase)
            {
                for (int k = 0; k < rawItems.Count; k++)
                {
                    rawItems[k] = (rawItems[k].text.ToUpperInvariant(), rawItems[k].type);
                }
            }

            float availW = Math.Max(20f, w - 16f);
            float availH = Math.Max(20f, h - 12f - ((rawItems.Count - 1) * spacing));

            float timeFontSize = _config.DateTimeFontSize > 0 ? _config.DateTimeFontSize : 22f;

            if (_config.DateTimeAutoScaleFont && rawItems.Count > 0)
            {
                if (rawItems.Count == 1)
                {
                    float targetSize = Math.Max(9f, Math.Min(160f, availH * 0.70f));
                    using (var fTest = new Font(fontFam, targetSize, baseStyle))
                    {
                        var sz = g.MeasureString(rawItems[0].text, fTest);
                        if (sz.Width > availW && sz.Width > 0)
                            targetSize = Math.Max(8f, targetSize * (availW / sz.Width));
                    }
                    timeFontSize = targetSize;
                }
                else
                {
                    float perLineH = availH / rawItems.Count;
                    float targetSize = Math.Max(8f, Math.Min(120f, perLineH * 0.62f));

                    for (int iter = 0; iter < 3; iter++)
                    {
                        float maxLineW = 0f;
                        float totalLinesH = 0f;
                        using (var fTest = new Font(fontFam, targetSize, baseStyle))
                        {
                            foreach (var item in rawItems)
                            {
                                var sz = g.MeasureString(item.text, fTest);
                                if (sz.Width > maxLineW) maxLineW = sz.Width;
                                totalLinesH += sz.Height;
                            }
                        }

                        if (maxLineW > availW && maxLineW > 0)
                            targetSize *= (availW / maxLineW) * 0.96f;
                        if (totalLinesH > availH && totalLinesH > 0)
                            targetSize *= (availH / totalLinesH) * 0.96f;
                    }
                    timeFontSize = Math.Max(8f, Math.Min(120f, targetSize));
                }
            }

            bool onlyDayOrDate = !showTime;
            using var timeFont = new Font(fontFam, timeFontSize, baseStyle);
            using var dayFont = new Font(fontFam, onlyDayOrDate && showDay && !showDate ? timeFontSize : Math.Max(8f, timeFontSize * (showTime ? 0.45f : 0.85f)), baseStyle);
            using var dateFont = new Font(fontFam, onlyDayOrDate && showDate && !showDay ? timeFontSize : Math.Max(7.5f, timeFontSize * (showTime ? 0.38f : 0.75f)), baseStyle);

            var lines = new List<(string text, Font font, Brush brush)>();
            foreach (var item in rawItems)
            {
                if (item.type == 0) lines.Add((item.text, timeFont, timeBrush));
                else if (item.type == 1) lines.Add((item.text, dayFont, titleBrush));
                else lines.Add((item.text, dateFont, subtitleBrush));
            }

            float totalContentH = 0;
            var lineSizes = new List<SizeF>();
            for (int i = 0; i < lines.Count; i++)
            {
                var sz = g.MeasureString(lines[i].text, lines[i].font);
                lineSizes.Add(sz);
                totalContentH += sz.Height;
                if (i > 0) totalContentH += spacing;
            }

            float curY = Math.Max(4f, (h - totalContentH) / 2f);

            for (int i = 0; i < lines.Count; i++)
            {
                var (text, font, brush) = lines[i];
                var sz = lineSizes[i];

                float x;
                if (align == 1) // Esquerda
                    x = 8f;
                else if (align == 2) // Direita
                    x = Math.Max(4f, w - sz.Width - 8f);
                else // Centro
                    x = Math.Max(4f, (w - sz.Width) / 2f);

                g.DrawString(text, font, brush, x, curY);
                curY += sz.Height + spacing;
            }

            // Moldura Estilo Formulário Principal
            DrawPreviewBorderAndGlow(g, w, h);
        }

        private void DrawCalendarMonthPreview(Graphics g, int w, int h)
        {
            if (_config == null) return;
            if (_config.FilledArea && _config.AreaOpacity > 0)
            {
                using var bgBrush = new SolidBrush(Color.FromArgb(_config.AreaOpacity, 16, 20, 26));
                g.FillRectangle(bgBrush, 0, 0, w, h);
            }

            DateTime today = DateTime.Today;
            var ci = new System.Globalization.CultureInfo("pt-BR");
            string monthYearStr = today.ToString("MMMM yyyy", ci).ToUpperInvariant();

            using var titleBrush = new SolidBrush(ApplyPreviewTextGlow(_config.GetTitleColor()));
            using var titleFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            using var headerFont = new Font("Segoe UI", 8f, FontStyle.Bold);
            using var dayFont = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            using var todayFont = new Font("Segoe UI", 8.5f, FontStyle.Bold);

            var mySz = g.MeasureString(monthYearStr, titleFont);
            float headerX = Math.Max(6f, (w - mySz.Width) / 2f);
            g.DrawString(monthYearStr, titleFont, titleBrush, headerX, 6);

            float curY = 6 + mySz.Height + 2;

            if (_config.TextShowDividers)
            {
                using var divPen = new Pen(_config.GetDividerColor(), 1f);
                g.DrawLine(divPen, 8, curY, w - 8, curY);
                curY += 4;
            }

            string[] weekDays = { "D", "S", "T", "Q", "Q", "S", "S" };
            float colW = (float)(w - 16) / 7f;

            Color weekendCol = Color.FromArgb(255, 82, 82);
            try { if (!string.IsNullOrWhiteSpace(_config.CalendarWeekendColorHex)) weekendCol = ColorTranslator.FromHtml(_config.CalendarWeekendColorHex); } catch { }
            using var weekendBrush = new SolidBrush(ApplyPreviewTextGlow(weekendCol));
            using var weekdayBrush = new SolidBrush(ApplyPreviewTextGlow(Color.FromArgb(170, 200, 220)));

            for (int i = 0; i < 7; i++)
            {
                var brush = (i == 0 || i == 6) ? weekendBrush : weekdayBrush;
                var sz = g.MeasureString(weekDays[i], headerFont);
                float x = 8 + (i * colW) + (colW - sz.Width) / 2f;
                g.DrawString(weekDays[i], headerFont, brush, x, curY);
            }

            curY += 15;

            DateTime firstOfMonth = new DateTime(today.Year, today.Month, 1);
            int startDayOfWeek = (int)firstOfMonth.DayOfWeek;
            int daysInMonth = DateTime.DaysInMonth(today.Year, today.Month);

            int availableH = Math.Max(60, h - (int)curY - 8);
            float rowH = Math.Max(14f, availableH / 6f);

            Color todayHighlightColor = _config.GetCalendarTodayColor();
            using var todayBgBrush = new SolidBrush(todayHighlightColor);
            using var todayTextBrush = new SolidBrush(Color.FromArgb(10, 10, 10));
            using var normalDayBrush = new SolidBrush(ApplyPreviewTextGlow(Color.FromArgb(235, 235, 235)));

            int dayCounter = 1;
            for (int row = 0; row < 6; row++)
            {
                if (dayCounter > daysInMonth) break;

                for (int col = 0; col < 7; col++)
                {
                    if (row == 0 && col < startDayOfWeek) continue;
                    if (dayCounter > daysInMonth) break;

                    float cx = 8 + (col * colW);
                    float cy = curY + (row * rowH);

                    string dStr = dayCounter.ToString();
                    bool isToday = (dayCounter == today.Day);

                    if (isToday)
                    {
                        float badgeSize = Math.Min(colW - 2, rowH - 2);
                        float bx = cx + (colW - badgeSize) / 2f;
                        float by = cy + (rowH - badgeSize) / 2f;
                        g.FillEllipse(todayBgBrush, bx, by, badgeSize, badgeSize);

                        var sz = g.MeasureString(dStr, todayFont);
                        float tx = cx + (colW - sz.Width) / 2f;
                        float ty = cy + (rowH - sz.Height) / 2f;
                        g.DrawString(dStr, todayFont, todayTextBrush, tx, ty);
                    }
                    else
                    {
                        var brush = (col == 0 || col == 6) ? weekendBrush : normalDayBrush;
                        var sz = g.MeasureString(dStr, dayFont);
                        float tx = cx + (colW - sz.Width) / 2f;
                        float ty = cy + (rowH - sz.Height) / 2f;
                        g.DrawString(dStr, dayFont, brush, tx, ty);
                    }

                    dayCounter++;
                }
            }

            // Moldura Estilo Formulário Principal
            DrawPreviewBorderAndGlow(g, w, h);
        }

        private void DrawWeatherForecastPreview(Graphics g, int w, int h)
        {
            if (_config == null) return;
            if (_config.FilledArea && _config.AreaOpacity > 0)
            {
                using var bgBrush = new SolidBrush(Color.FromArgb(_config.AreaOpacity, 16, 20, 26));
                g.FillRectangle(bgBrush, 0, 0, w, h);
            }

            var forecast = WeatherService.GetCachedOrFallback(_config.WeatherCity, _config.WeatherDaysCount);
            int count = Math.Clamp(_config.WeatherDaysCount, 1, Math.Min(7, forecast.Days.Count));
            if (count == 0) count = 4;

            float colW = (float)(w - 16) / count;
            using var dayFont = new Font("Segoe UI", 9f, FontStyle.Bold);
            using var tempFont = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            using var ppFont = new Font("Segoe UI", 7.5f, FontStyle.Regular);

            using var dayBrush = new SolidBrush(ApplyPreviewTextGlow(_config.GetTitleColor()));
            using var maxTempBrush = new SolidBrush(ApplyPreviewTextGlow(Color.White));
            using var minTempBrush = new SolidBrush(ApplyPreviewTextGlow(Color.FromArgb(170, 190, 205)));
            using var ppBrush = new SolidBrush(ApplyPreviewTextGlow(Color.FromArgb(0, 230, 255)));

            for (int i = 0; i < count; i++)
            {
                var day = forecast.Days[i];
                float colX = 8 + (i * colW);

                var daySz = g.MeasureString(day.DayName, dayFont);
                float dayX = colX + (colW - daySz.Width) / 2f;
                g.DrawString(day.DayName, dayFont, dayBrush, dayX, 8);

                // 2. Ícone Climático Vetorial GDI+
                float iconY = 8 + daySz.Height + 2;
                float tempY = iconY;
                if (_config.WeatherShowIcons)
                {
                    float iconSize = Math.Max(24f, Math.Min(colW * 0.55f, h * 0.35f));
                    float iconX = colX + (colW - iconSize) / 2f;
                    DrawWeatherIconPreview(g, day.WeatherCode, new RectangleF(iconX, iconY, iconSize, iconSize));
                    tempY = iconY + iconSize + 3;
                }

                // 3. Temperaturas (Máx / Mín: 24° / 16°)
                if (_config.WeatherShowMinMax)
                {
                    bool isFahr = string.Equals(_config.WeatherUnit, "°F", StringComparison.OrdinalIgnoreCase);
                    float tMax = isFahr ? (day.TempMax * 9f / 5f + 32f) : day.TempMax;
                    float tMin = isFahr ? (day.TempMin * 9f / 5f + 32f) : day.TempMin;
                    string tempStr = $"{tMax:0}° / {tMin:0}°";
                    var tempSz = g.MeasureString(tempStr, tempFont);
                    float tempX = colX + (colW - tempSz.Width) / 2f;
                    g.DrawString(tempStr, tempFont, maxTempBrush, tempX, tempY);

                    // 4. Precipitação (PP 90%)
                    if (_config.WeatherShowPrecipitation)
                    {
                        string ppStr = $"PP {day.PrecipitationProbability}%";
                        var ppSz = g.MeasureString(ppStr, ppFont);
                        float ppX = colX + (colW - ppSz.Width) / 2f;
                        float ppY = tempY + tempSz.Height;
                        if (ppY + ppSz.Height <= h - 4)
                        {
                            g.DrawString(ppStr, ppFont, ppBrush, ppX, ppY);
                        }
                    }
                }
            }

            // Moldura Estilo Formulário Principal
            DrawPreviewBorderAndGlow(g, w, h);
        }

        private void DrawWeatherIconPreview(Graphics g, int weatherCode, RectangleF rect)
        {
            float cx = rect.X + rect.Width / 2f;
            float cy = rect.Y + rect.Height / 2f;
            float r = rect.Width * 0.35f;

            if (weatherCode == 0)
            {
                using var sunBrush = new SolidBrush(Color.FromArgb(255, 213, 79));
                g.FillEllipse(sunBrush, cx - r, cy - r, r * 2, r * 2);
                using var rayPen = new Pen(Color.FromArgb(255, 213, 79), 1.5f);
                for (int a = 0; a < 8; a++)
                {
                    double angle = a * (Math.PI / 4.0);
                    float x1 = (float)(cx + Math.Cos(angle) * (r + 2));
                    float y1 = (float)(cy + Math.Sin(angle) * (r + 2));
                    float x2 = (float)(cx + Math.Cos(angle) * (r + 5));
                    float y2 = (float)(cy + Math.Sin(angle) * (r + 5));
                    g.DrawLine(rayPen, x1, y1, x2, y2);
                }
                return;
            }

            if (weatherCode is 1 or 2)
            {
                using var sunBrush = new SolidBrush(Color.FromArgb(255, 213, 79));
                g.FillEllipse(sunBrush, cx - r * 0.4f, cy - r * 0.9f, r * 1.3f, r * 1.3f);
                DrawCloudShapePreview(g, cx - r * 0.3f, cy + r * 0.1f, r * 1.2f, Color.FromArgb(220, 235, 245));
                return;
            }

            if (weatherCode is 51 or 53 or 55 or 61 or 63 or 65 or 80 or 81 or 82)
            {
                DrawCloudShapePreview(g, cx, cy - r * 0.3f, r * 1.4f, Color.FromArgb(176, 190, 205));
                using var rainPen = new Pen(Color.FromArgb(64, 196, 255), 1.5f);
                float dropY = cy + r * 0.6f;
                g.DrawLine(rainPen, cx - r * 0.6f, dropY, cx - r * 0.8f, dropY + r * 0.6f);
                g.DrawLine(rainPen, cx - r * 0.1f, dropY + 2, cx - r * 0.3f, dropY + r * 0.6f + 2);
                g.DrawLine(rainPen, cx + r * 0.4f, dropY, cx + r * 0.2f, dropY + r * 0.6f);
                return;
            }

            if (weatherCode is 95 or 96 or 99)
            {
                DrawCloudShapePreview(g, cx, cy - r * 0.35f, r * 1.4f, Color.FromArgb(100, 115, 130));
                using var boltPen = new Pen(Color.FromArgb(255, 235, 59), 2f);
                float bx = cx;
                float by = cy + r * 0.4f;
                PointF[] bolt = {
                    new PointF(bx, by),
                    new PointF(bx - 4, by + 6),
                    new PointF(bx + 1, by + 6),
                    new PointF(bx - 3, by + 13)
                };
                g.DrawLines(boltPen, bolt);
                return;
            }

            DrawCloudShapePreview(g, cx, cy, r * 1.5f, Color.FromArgb(207, 216, 220));
        }

        private void DrawCloudShapePreview(Graphics g, float cx, float cy, float scale, Color color)
        {
            using var brush = new SolidBrush(color);
            float baseW = scale * 1.6f;
            float baseH = scale * 0.7f;
            g.FillEllipse(brush, cx - baseW * 0.5f, cy, baseW, baseH);
            g.FillEllipse(brush, cx - scale * 0.6f, cy - scale * 0.35f, scale * 0.8f, scale * 0.8f);
            g.FillEllipse(brush, cx - scale * 0.15f, cy - scale * 0.55f, scale * 0.95f, scale * 0.95f);
        }

        private void DrawTextTableConkyPreview(Graphics g, int w, int h)
        {
            if (_config == null) return;

            if (_config.FilledArea && _config.AreaOpacity > 0)
            {
                using var bgBrush = new SolidBrush(Color.FromArgb(_config.AreaOpacity, 16, 20, 26));
                g.FillRectangle(bgBrush, 0, 0, w, h);
            }

            FontStyle fStyle = FontStyle.Regular;
            if (_config.TextFontStyleBold) fStyle |= FontStyle.Bold;
            if (_config.TextFontItalic) fStyle |= FontStyle.Italic;
            if (_config.TextFontUnderline) fStyle |= FontStyle.Underline;
            if (_config.TextFontStrikeout) fStyle |= FontStyle.Strikeout;

            string fontFamily = string.IsNullOrWhiteSpace(_config.TextFontFamily) ? "Segoe UI" : _config.TextFontFamily;
            float fontSize = _config.TextFontSize > 0 ? _config.TextFontSize : 9.5f;

            if (_config.TextAutoScaleFont && _config.Series.Count > 0)
            {
                int totalRows = _config.Series.Count + (_config.ShowTitle ? 1 : 0);
                float availH = Math.Max(20f, h - 14f - (totalRows * _config.TextLineSpacing));
                float calcSize = Math.Max(7f, Math.Min(24f, (availH / totalRows) * 0.70f));
                fontSize = calcSize;
            }

            using var font = new Font(fontFamily, fontSize, fStyle);
            using var fontTitle = new Font(fontFamily, Math.Max(8f, fontSize + 0.5f), FontStyle.Bold);

            int padX = 8;
            int curY = 6;

            // Cabeçalho de Logo ASCII Estilo Neofetch / Terminal
            if (_config.ShowAsciiLogoHeader)
            {
                var logoLines = AsciiArtService.PrLogoCompact;
                using var asciiFont = new Font("Consolas", 6.5f, FontStyle.Bold);
                Color logoCol = _config.Series.Count > 0 ? _config.Series[0].GetColor() : Color.FromArgb(0, 255, 204);
                using var asciiBrush = new SolidBrush(ApplyPreviewTextGlow(logoCol));
                foreach (var l in logoLines)
                {
                    if (curY >= h - 4) break;
                    g.DrawString(l, asciiFont, asciiBrush, padX, curY);
                    curY += 10;
                }
                curY += 2;
            }

            // Título Conky
            if (_config.ShowTitle && !string.IsNullOrWhiteSpace(_config.Title))
            {
                using var titleBrush = new SolidBrush(ApplyPreviewTextGlow(_config.GetTitleColor()));
                string dispTitle = _config.TextForceUpperCase ? _config.Title.ToUpperInvariant() : _config.Title;
                var titleSize = g.MeasureString(dispTitle, fontTitle);
                g.DrawString(dispTitle, fontTitle, titleBrush, padX, curY);

                if (_config.TextShowDividers)
                {
                    float lineY = curY + titleSize.Height / 2f;
                    float lineStartX = padX + titleSize.Width + 8;
                    if (lineStartX < w - padX)
                    {
                        using var divPen = new Pen(_config.GetDividerColor(), 1f);
                        g.DrawLine(divPen, lineStartX, lineY, w - padX, lineY);
                    }
                }
                curY += (int)titleSize.Height + _config.TextLineSpacing + 2;
            }

            Color defaultLabelCol = Color.FromArgb(128, 216, 255);
            try { defaultLabelCol = ColorTranslator.FromHtml(_config.TextLabelColorHex); } catch { }
            Color defaultValueCol = Color.White;
            try { defaultValueCol = ColorTranslator.FromHtml(_config.TextValueColorHex); } catch { }

            using var labelBrush = new SolidBrush(ApplyPreviewTextGlow(defaultLabelCol));

            for (int i = 0; i < _config.Series.Count; i++)
            {
                var sCfg = _config.Series[i];
                string label = _config.TextForceUpperCase ? sCfg.Label.ToUpperInvariant() : sCfg.Label;
                string valStr;

                // 1. Checa se é sensor de texto de hardware
                string hwText = SystemInfoService.GetHardwareStringValue(sCfg.SensorId);
                if (!string.IsNullOrEmpty(hwText))
                {
                    valStr = hwText;
                }
                else if (sCfg.SensorId.StartsWith("disk_space_") || sCfg.SensorId.StartsWith("usb_space_"))
                {
                    string driveLetter = sCfg.SensorId.Replace("disk_space_", "").Replace("usb_space_", "").ToUpperInvariant();
                    var drive = DriveInfo.GetDrives().FirstOrDefault(d => d.IsReady && d.Name.StartsWith(driveLetter, StringComparison.OrdinalIgnoreCase));
                    if (drive != null)
                    {
                        double totalGb = drive.TotalSize / (1024.0 * 1024 * 1024);
                        double freeGb = drive.TotalFreeSpace / (1024.0 * 1024 * 1024);
                        double usedGb = Math.Max(0, totalGb - freeGb);
                        double pct = totalGb > 0 ? (usedGb / totalGb * 100.0) : 0;
                        valStr = $"{usedGb:0.#} GB / {totalGb:0.#} GB ({pct:0.#}%)";
                    }
                    else
                    {
                        valStr = "256 GB / 512 GB (50%)";
                    }
                }
                else if (sCfg.SensorId.StartsWith("disk_read_") || sCfg.SensorId.StartsWith("disk_write_") || 
                         sCfg.SensorId.StartsWith("usb_transfer_") || sCfg.SensorId.Contains("_down") || sCfg.SensorId.Contains("_up"))
                {
                    float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                    if (curVal > 0)
                    {
                        if (curVal >= 1024 * 1024) valStr = $"{curVal / (1024 * 1024):0.1} MB/s";
                        else if (curVal >= 1024) valStr = $"{curVal / 1024:0.1} KB/s";
                        else valStr = $"{curVal:0.#} B/s";
                    }
                    else
                    {
                        valStr = "12.4 MB/s";
                    }
                }
                else if (sCfg.SensorId == "ram_used_gb")
                {
                    float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                    valStr = curVal > 0 ? $"{curVal:0.1} GB" : "8.2 GB";
                }
                else
                {
                    float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                    valStr = curVal > 0 ? $"{curVal:0.#}%" : $"{28 + (i * 12) % 65}%";
                }

                if (_config.TextForceUpperCase)
                {
                    valStr = valStr.ToUpperInvariant();
                }

                var lblSize = g.MeasureString(label, font);
                var valSize = g.MeasureString(valStr, font);
                float rowH = Math.Max(lblSize.Height, valSize.Height);

                if (curY + rowH > h - 4) break;

                // Desenha rótulo
                g.DrawString(label, font, labelBrush, padX, curY);

                // Desenha valor
                Color valColor = _config.TextUseSeriesColors ? sCfg.GetColor() : defaultValueCol;
                using var valBrush = new SolidBrush(ApplyPreviewTextGlow(valColor));

                float valX;
                if (_config.TextValueAlign == 0) // Direita
                {
                    valX = w - padX - valSize.Width;
                }
                else // Esquerda
                {
                    valX = padX + lblSize.Width + 14;
                }

                g.DrawString(valStr, font, valBrush, valX, curY);

                curY += (int)rowH + _config.TextLineSpacing;
            }

            if (_config.TextShowDividers && curY < h - 4)
            {
                using var divPen = new Pen(_config.GetDividerColor(), 1f);
                g.DrawLine(divPen, padX, curY + 2, w - padX, curY + 2);
            }

            // Moldura Estilo Formulário Principal
            DrawPreviewBorderAndGlow(g, w, h);
        }

        private void DrawNotesCheatSheetPreview(Graphics g, int w, int h)
        {
            if (_config == null) return;

            if (_config.FilledArea && _config.AreaOpacity > 0)
            {
                using var bgBrush = new SolidBrush(Color.FromArgb(_config.AreaOpacity, 16, 20, 26));
                g.FillRectangle(bgBrush, 0, 0, w, h);
            }

            FontStyle fStyle = FontStyle.Regular;
            if (_config.TextFontStyleBold) fStyle |= FontStyle.Bold;
            if (_config.TextFontItalic) fStyle |= FontStyle.Italic;
            if (_config.TextFontUnderline) fStyle |= FontStyle.Underline;
            if (_config.TextFontStrikeout) fStyle |= FontStyle.Strikeout;

            string fontFamily = string.IsNullOrWhiteSpace(_config.TextFontFamily) ? "Segoe UI" : _config.TextFontFamily;
            float fontSize = _config.TextFontSize > 0 ? _config.TextFontSize : 9.5f;

            using var font = new Font(fontFamily, fontSize, fStyle);
            using var fontTitle = new Font(fontFamily, Math.Max(8f, fontSize + 0.5f), FontStyle.Bold);
            using var keyFont = new Font("Consolas", Math.Max(7.5f, fontSize - 0.5f), FontStyle.Bold);

            int padX = 8;
            int curY = 6;

            if (_config.ShowTitle && !string.IsNullOrWhiteSpace(_config.Title))
            {
                using var titleBrush = new SolidBrush(ApplyPreviewTextGlow(_config.GetTitleColor()));
                string dispTitle = _config.TextForceUpperCase ? _config.Title.ToUpperInvariant() : _config.Title;
                var titleSize = g.MeasureString(dispTitle, fontTitle);
                g.DrawString(dispTitle, fontTitle, titleBrush, padX, curY);

                if (_config.TextShowDividers)
                {
                    float lineY = curY + titleSize.Height / 2f;
                    float lineStartX = padX + titleSize.Width + 8;
                    if (lineStartX < w - padX)
                    {
                        using var divPen = new Pen(_config.GetDividerColor(), 1f);
                        g.DrawLine(divPen, lineStartX, lineY, w - padX, lineY);
                    }
                }
                curY += (int)titleSize.Height + _config.TextLineSpacing + 2;
            }

            Color leftColor = _config.GetNotesLeftColor();
            Color rightColor = _config.GetNotesRightColor();
            using var leftBrush = new SolidBrush(ApplyPreviewTextGlow(leftColor));
            using var rightBrush = new SolidBrush(ApplyPreviewTextGlow(rightColor));

            string rawText = _config.NotesRawText ?? "";
            if (string.IsNullOrWhiteSpace(rawText))
            {
                rawText = "Win + D = Mostrar Desktop\r\nWin + L = Bloquear PC\r\nCtrl + Shift + Esc = Taskmgr";
            }
            string[] lines = rawText.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);

            if (_config.NotesDisplayMode == 0) // Cheat Sheet 2 Colunas
            {
                foreach (string line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    if (curY >= h - 4) break;

                    string keyPart = line.Trim();
                    string descPart = "";

                    string[] seps = new[] { "->", "=", ":", "|" };
                    foreach (var sep in seps)
                    {
                        if (line.Contains(sep))
                        {
                            int idx = line.IndexOf(sep);
                            keyPart = line.Substring(0, idx).Trim();
                            descPart = line.Substring(idx + sep.Length).Trim();
                            break;
                        }
                    }

                    if (_config.TextForceUpperCase)
                    {
                        keyPart = keyPart.ToUpperInvariant();
                        descPart = descPart.ToUpperInvariant();
                    }

                    var keySz = g.MeasureString(keyPart, keyFont);
                    var descSz = g.MeasureString(descPart, font);
                    float rowH = Math.Max(keySz.Height + 4, descSz.Height);

                    float keyBadgeW = keySz.Width + 8;
                    var badgeRect = new RectangleF(padX, curY, keyBadgeW, keySz.Height + 2);
                    using var badgeFill = new SolidBrush(Color.FromArgb(35, leftColor.R, leftColor.G, leftColor.B));
                    using var badgeBorder = new Pen(Color.FromArgb(120, leftColor.R, leftColor.G, leftColor.B), 1f);
                    g.FillRectangle(badgeFill, badgeRect);
                    g.DrawRectangle(badgeBorder, badgeRect.X, badgeRect.Y, badgeRect.Width, badgeRect.Height);

                    g.DrawString(keyPart, keyFont, leftBrush, padX + 4, curY + 1);

                    float descX = padX + keyBadgeW + 8;
                    float maxDescW = Math.Max(20f, w - padX - descX);
                    var descRect = new RectangleF(descX, curY + 1, maxDescW, rowH);
                    g.DrawString(descPart, font, rightBrush, descRect);

                    curY += (int)rowH + _config.TextLineSpacing + 2;

                    if (_config.TextShowDividers && curY < h - 4)
                    {
                        using var divPen = new Pen(_config.GetDividerColor(), 1f);
                        g.DrawLine(divPen, padX, curY - 1, w - padX, curY - 1);
                    }
                }
            }
            else // Modo 1: Multiline Notes
            {
                float remainH = Math.Max(20f, h - curY - 4);
                var textRect = new RectangleF(padX, curY, w - (padX * 2), remainH);
                string textToDraw = _config.TextForceUpperCase ? rawText.ToUpperInvariant() : rawText;
                g.DrawString(textToDraw, font, leftBrush, textRect);
            }

            DrawPreviewBorderAndGlow(g, w, h);
        }

        private void DrawAsciiLogoNeofetchPreview(Graphics g, int w, int h)
        {
            if (_config == null) return;

            if (_config.FilledArea && _config.AreaOpacity > 0)
            {
                using var bgBrush = new SolidBrush(Color.FromArgb(_config.AreaOpacity, 16, 20, 26));
                g.FillRectangle(bgBrush, 0, 0, w, h);
            }

            var lines = AsciiArtService.GetLogoLines(_config.AsciiLogoVariant);
            if (lines.Length == 0) return;

            string fontFamily = "Consolas";
            int maxLineLen = lines.Max(l => l.Length);
            float fontWApprox = (w - 16f) / Math.Max(10, maxLineLen);
            float fontHApprox = (h - 16f) / Math.Max(5, lines.Length);
            float fontSize = Math.Max(5.5f, Math.Min(14f, Math.Min(fontWApprox * 1.6f, fontHApprox * 0.75f)));

            using var asciiFont = new Font(fontFamily, fontSize, FontStyle.Bold);

            Color logoCol = _config.Series.Count > 0 ? _config.Series[0].GetColor() : Color.FromArgb(0, 230, 255);
            using var asciiBrush = new SolidBrush(ApplyPreviewTextGlow(logoCol));

            float curY = 6;
            foreach (var line in lines)
            {
                if (curY >= h - 4) break;
                g.DrawString(line, asciiFont, asciiBrush, 8, curY);
                curY += fontSize * 1.25f;
            }

            DrawPreviewBorderAndGlow(g, w, h);
        }

        private void ApplyTheme()
        {
            bool isDark = Master.biblioteca.DayNight == 1;
            Color bg = isDark ? Color.FromArgb(40, 40, 40) : Color.FromArgb(235, 235, 235);
            Color fg = isDark ? Color.White : Color.Black;

            this.BackColor = bg;
            this.ForeColor = fg;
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
                _tip?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
