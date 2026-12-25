using Master.Controls;
using Master.Models;
using Master.Services;

namespace Master.Forms;

public partial class DesktopHudEditorForm
{
    private static string ToHex(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    private void RebuildColorRows()
    {
        if (_config == null || _pnlColorsContent == null) return;
        var config = _config;
        _pnlColorsContent.SuspendLayout();
        while (_pnlColorsContent.Controls.Count > 0)
        {
            var control = _pnlColorsContent.Controls[0];
            _pnlColorsContent.Controls.RemoveAt(0);
            control.Dispose();
        }

        int y = 8;
        int column = 0;
        void Group(string caption)
        {
            if (column != 0) y += 29;
            column = 0;
            var label = new Label { Text = caption, AutoSize = true, Location = new Point(10, y), ForeColor = Color.White };
            _pnlColorsContent.Controls.Add(label);
            y += 22;
        }

        void Row(string name, Func<Color> get, Action<string> set, Action? reset = null)
        {
            var button = MakeColorButton(name, get, set, reset);
            button.Location = new Point(10 + column * 215, y);
            button.Size = new Size(207, 25);
            _pnlColorsContent.Controls.Add(button);
            column++;
            if (column == 2)
            {
                y += 29;
                column = 0;
            }
        }

        void Role(string name, HudColorRole role, Color fallback) =>
            Row(name, () => config.GetElementColor(role, fallback), hex => config.ElementColors[role] = hex,
                () => config.ElementColors.Remove(role));

        if (EditingTransparentDesign)
        {
            Row(config.GraphStyle == HudGraphStyle.AudioWave ? "Cor da onda" : "Cor do design", config.GetTitleColor,
                hex => config.TitleColorHex = hex, () => config.TitleColorHex = "#FFFFFF");
            FinishColorRows();
            return;
        }

        Group("Título, fundo e moldura");
        if (_shortcutBar == null) Row("Título", config.GetTitleColor, hex => config.TitleColorHex = hex);
        Row(config.GraphStyle == HudGraphStyle.DecorativePanel ? "Cor inicial do gradiente" : "Fundo do widget",
            config.GetBackgroundColor, hex => config.BackgroundColorHex = hex);
        Row("Moldura", config.GetBorderColor, hex => config.BorderColorHex = hex, () => config.BorderColorHex = "");
        if (_shortcutBar == null && _desktopCard == null) Row("Linhas divisórias", config.GetDividerColor, hex => config.DividerColorHex = hex, () => config.DividerColorHex = "");
        if (config.GraphStyle != HudGraphStyle.DecorativePanel)
            Role("Fundo · fim do gradiente", HudColorRole.BackgroundGradient, config.GetBackgroundColor());
        Role("Glass · reflexo superior", HudColorRole.GlassHighlight, Color.White);
        Role("Glass · reflexo inferior", HudColorRole.GlassShadow, Color.Gainsboro);
        Role("Glass · contorno", HudColorRole.GlassRim, Color.White);

        if (_shortcutBar != null)
        {
            Group("Atalhos");
            Role("Destaque ao passar o mouse", HudColorRole.ShortcutHover, Color.FromArgb(155, 207, 135));
            Role("Ícone padrão e setas", HudColorRole.ShortcutIcon, Color.WhiteSmoke);
            Row("Símbolo da barra vazia", config.GetTitleColor, hex => config.TitleColorHex = hex);
            FinishColorRows();
            return;
        }

        if (_desktopCard != null)
        {
            Group("Card");
            Role("Ícone", HudColorRole.ShortcutIcon, Color.FromArgb(30, 30, 30));
            Role("Estado ativo e nível", HudColorRole.ShortcutHover, Color.FromArgb(153, 153, 153));
            Role("Fundo dos botões", HudColorRole.ChartTrack, Color.FromArgb(93, 93, 93));
            FinishColorRows();
            return;
        }

        Color title = config.GetTitleColor();
        Color firstSeries = config.GetVisibleSeries().FirstOrDefault()?.GetColor() ?? Color.FromArgb(0, 255, 204);
        switch (config.GraphStyle)
        {
            case HudGraphStyle.TextTableConky:
                Group("Tabela de informações");
                Row("Rótulos", () => HudWidgetConfig.ReadColor(config.TextLabelColorHex, Color.LightSkyBlue),
                    hex => config.TextLabelColorHex = hex);
                Row("Valores", () => HudWidgetConfig.ReadColor(config.TextValueColorHex, Color.White),
                    hex => config.TextValueColorHex = hex);
                Role("Arte ASCII", HudColorRole.AsciiText, firstSeries);
                break;
            case HudGraphStyle.DecorativePanel:
                Group("Cores do gradiente");
                for (int i = 1; i < config.GradientColorCount; i++)
                {
                    int stop = i;
                    Row($"Cor {stop + 1}", () => config.GetPanelColor(stop), hex =>
                    {
                        while (config.PanelColors.Count < stop) config.PanelColors.Add(config.BackgroundColorHex);
                        config.PanelColors[stop - 1] = hex;
                    });
                }
                break;
            case HudGraphStyle.DateTimeAnalog:
                Group("Relógio analógico");
                Role("Aro e centro", HudColorRole.ClockFace, Color.Gainsboro);
                Role("Marcações e números", HudColorRole.ClockMarks, Color.Gainsboro);
                Role("Ponteiro das horas", HudColorRole.ClockHoursHand, Color.WhiteSmoke);
                Role("Ponteiro dos minutos", HudColorRole.ClockMinutesHand, Color.WhiteSmoke);
                Role("Ponteiro dos segundos", HudColorRole.ClockSecondsHand, Color.OrangeRed);
                break;
            case HudGraphStyle.DateTimeDigital:
                Group("Relógio e data");
                Role("Hora", HudColorRole.ClockTime, firstSeries);
                Role("Dia da semana", HudColorRole.ClockDay, title);
                Role("Data", HudColorRole.ClockDate, Color.White);
                break;
            case HudGraphStyle.CalendarMonth:
                Group("Calendário");
                Role("Cabeçalho dos dias úteis", HudColorRole.CalendarWeekday, Color.LightSteelBlue);
                Role("Dias úteis", HudColorRole.CalendarDay, Color.WhiteSmoke);
                Row("Fim de semana", config.GetCalendarWeekendColor, hex => config.CalendarWeekendColorHex = hex,
                    () => config.CalendarWeekendColorHex = "");
                Row("Fundo de hoje", config.GetCalendarTodayColor, hex => config.CalendarHighlightTodayColorHex = hex);
                Role("Número de hoje", HudColorRole.CalendarTodayText, Color.FromArgb(10, 10, 10));
                break;
            case HudGraphStyle.WeatherForecast:
                Group("Previsão do tempo");
                Role("Nome dos dias", HudColorRole.WeatherDay, title);
                Role("Temperatura máxima", HudColorRole.WeatherMaximum, Color.White);
                Role("Temperatura mínima", HudColorRole.WeatherMinimum, Color.LightSteelBlue);
                Role("Precipitação", HudColorRole.WeatherPrecipitation, Color.DeepSkyBlue);
                Role("Sol", HudColorRole.WeatherSun, Color.Gold);
                Role("Nuvens", HudColorRole.WeatherCloud, Color.LightSlateGray);
                Role("Chuva", HudColorRole.WeatherRain, Color.DeepSkyBlue);
                Role("Raios", HudColorRole.WeatherLightning, Color.Yellow);
                Role("Neve", HudColorRole.WeatherSnow, Color.White);
                break;
            case HudGraphStyle.NotesCheatSheet:
                Group("Anotações e atalhos");
                if (config.NotesDisplayMode == 2)
                {
                    Row("Prompt do terminal", config.GetNotesLeftColor, hex => config.NotesLeftColorHex = hex);
                    Row("Texto da nota", config.GetNotesRightColor, hex => config.NotesRightColorHex = hex);
                    break;
                }
                Row("Teclas e primeira coluna", config.GetNotesLeftColor, hex => config.NotesLeftColorHex = hex);
                Row("Descrição e segunda coluna", config.GetNotesRightColor, hex => config.NotesRightColorHex = hex);
                Role("Fundo da tecla", HudColorRole.NotesBadge, config.GetNotesLeftColor());
                Role("Contorno da tecla", HudColorRole.NotesBadgeBorder, config.GetNotesLeftColor());
                break;
            case HudGraphStyle.AsciiLogoNeofetch:
                Group("Arte ASCII");
                Color asciiColor = config.AsciiLogoVariant switch
                {
                    3 => Color.FromArgb(233, 84, 32),
                    4 => Color.FromArgb(135, 207, 62),
                    _ => firstSeries
                };
                Role("Texto", HudColorRole.AsciiText, asciiColor);
                break;
            default:
                Group("Legenda e textos do gráfico");
                Role("Rótulo da legenda", HudColorRole.LegendLabel, title);
                Role("Valor da legenda", HudColorRole.LegendValue, title);
                Role("Quadrado da legenda", HudColorRole.LegendMarker, firstSeries);
                var style = config.GraphStyle;
                bool gauge = style is HudGraphStyle.HalfGauge or HudGraphStyle.ArcGauge240 or HudGraphStyle.FullCircularGauge;
                if (gauge || style is HudGraphStyle.DonutChart or HudGraphStyle.CircleProgress or HudGraphStyle.LinearProgressBar)
                    Role("Valor dentro do gráfico", HudColorRole.ChartValue, Color.White);
                if (style is HudGraphStyle.RadarSpider or HudGraphStyle.HalfGauge)
                    Role("Números da escala", HudColorRole.ChartScale, Color.LightSteelBlue);
                Group("Gráfico e barras de progresso");
                if (HasChartFill(style))
                    Role("Preenchimento padrão", HudColorRole.ChartFill, firstSeries);
                if (gauge || style is HudGraphStyle.Equalizer or HudGraphStyle.CircleProgress or HudGraphStyle.LinearProgressBar or HudGraphStyle.VerticalProgressBar)
                    Role("Trilho / nível inativo", HudColorRole.ChartTrack, Color.White);
                if (style is HudGraphStyle.SmoothLine or HudGraphStyle.AreaGradient or HudGraphStyle.Bars or HudGraphStyle.DigitalStep or
                    HudGraphStyle.Dots or HudGraphStyle.RadarSpider or HudGraphStyle.ArcGauge240 or HudGraphStyle.LinearProgressBar or
                    HudGraphStyle.Waveform or HudGraphStyle.CircleProgress)
                    Role("Grade e linhas de escala", HudColorRole.ChartGrid, Color.LightSteelBlue);
                if (style is HudGraphStyle.RadarSpider or HudGraphStyle.FullCircularGauge or HudGraphStyle.PieChart)
                    Role("Contorno do gráfico", HudColorRole.ChartOutline, Color.LightSteelBlue);
                if (gauge || style is HudGraphStyle.RadarSpider or HudGraphStyle.Lollipop)
                    Role("Marcador e eixo do ponteiro", HudColorRole.ChartMarker, Color.White);
                if (gauge)
                    Role("Ponteiro", HudColorRole.ChartNeedle, Color.White);
                if (style == HudGraphStyle.VerticalProgressBar)
                    Role("Indicador de pico", HudColorRole.ChartPeak, Color.White);
                if (style is HudGraphStyle.SmoothLine or HudGraphStyle.AreaGradient)
                    Role("Cor do aviso de pico", HudColorRole.ChartPeak, Color.FromArgb(255, 50, 50));
                if (style == HudGraphStyle.PieChart)
                    Role("Centro do gráfico de pizza", HudColorRole.ChartCenter, Color.FromArgb(18, 18, 22));
                break;
        }

        if (config.Series.Count > 0 && ((int)config.GraphStyle <= (int)HudGraphStyle.TextTableConky ||
            config.GraphStyle is HudGraphStyle.DateTimeDigital or HudGraphStyle.AsciiLogoNeofetch))
        {
            Group("Paletas para os sensores");
            int palX = 10;
            int palY = y;
            const int palBtnW = 65;
            AddPaletteBtn(_pnlColorsContent, "⚡ Neon", palBtnW, palY, ref palX, new[] { "#00E5FF", "#00E676", "#FFD600", "#FF3D00", "#E040FB" }, "Paleta com ciano, verde, amarelo, laranja e magenta brilhantes");
            AddPaletteBtn(_pnlColorsContent, "🟩 Matrix", palBtnW, palY, ref palX, new[] { "#00E676", "#00C853", "#69F0AE", "#B9F6CA", "#007E33" }, "Tons degradê de verde digital Matrix");
            AddPaletteBtn(_pnlColorsContent, "🟦 Ciano", palBtnW, palY, ref palX, new[] { "#00E5FF", "#00B0FF", "#80D8FF", "#0091EA", "#40C4FF" }, "Tons de azul e ciano sci-fi");
            AddPaletteBtn(_pnlColorsContent, "🟧 Âmbar", palBtnW, palY, ref palX, new[] { "#FF9100", "#FF6D00", "#FFA000", "#FFD54F", "#FFB74D" }, "Tons retrô de âmbar e laranja");
            AddPaletteBtn(_pnlColorsContent, "⬜ Minimal", palBtnW, palY, ref palX, new[] { "#FFFFFF", "#E0E0E0", "#BDBDBD", "#9E9E9E", "#757575" }, "Tons monocromáticos de branco e cinza");
            AddPaletteBtn(_pnlColorsContent, "🟥 Fogo", palBtnW, palY, ref palX, new[] { "#FF1744", "#D50000", "#FF5252", "#FF8A80", "#B71C1C" }, "Tons intensos de vermelho e carmesim");
            y += 32;

            Group("Cores de cada sensor");
            foreach (var series in config.Series)
            {
                string name = string.IsNullOrWhiteSpace(series.Label) ? series.SensorId : series.Label;
                Row(name, series.GetColor, hex => series.ColorHex = hex);
            }
        }

        FinishColorRows();

        void FinishColorRows()
        {
            _pnlColorsContent.Height = y + (column != 0 ? 37 : 8);
            _pnlColorsContent.ResumeLayout();
            PanelTheme.Apply(_pnlColorsContent);
            _colorsScroll.RefreshScroll();
        }
    }

    private static bool HasChartFill(HudGraphStyle style) =>
        style is HudGraphStyle.AreaGradient or HudGraphStyle.Bars or HudGraphStyle.RadarSpider or
            HudGraphStyle.Coxcomb or HudGraphStyle.LinearProgressBar or HudGraphStyle.VerticalProgressBar or
            HudGraphStyle.PieChart or HudGraphStyle.Waveform;

    private Control MakeColorButton(string name, Func<Color> get, Action<string> set, Action? reset)
    {
        var row = new Panel { BackColor = Color.Transparent };
        var button = new Button
        {
            Location = new Point(0, 3),
            Size = new Size(19, 19),
            AccessibleName = name,
            FlatStyle = FlatStyle.Flat,
            UseVisualStyleBackColor = false,
            Cursor = Cursors.Hand,
            Tag = "theme-fixed"
        };
        var label = new Label
        {
            Text = name,
            Location = new Point(25, 0),
            Size = new Size(150, 25),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft,
            BackColor = Color.Transparent
        };
        row.Controls.AddRange([button, label]);
        row.Resize += (_, _) => label.Width = Math.Max(0, row.Width - 25);

        void RefreshSwatch()
        {
            button.BackColor = Color.FromArgb(255, get());
            button.FlatAppearance.BorderColor = PanelTheme.On(button.BackColor);
        }

        RefreshSwatch();
        _tip.SetToolTip(button, reset == null ? name : $"{name} · clique direito para restaurar");
        _tip.SetToolTip(label, name);
        button.Click += (_, _) =>
        {
            using var dialog = new ColorDialog { Color = Color.FromArgb(255, get()), FullOpen = true };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            set(ToHex(dialog.Color));
            RefreshSwatch();
            _pnlPreview.Invalidate();
        };
        if (reset != null)
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add("Restaurar cor padrão", null, (_, _) =>
            {
                reset();
                RefreshSwatch();
                _pnlPreview.Invalidate();
            });
            menu.Opening += (_, _) => DarkMenuRenderer.ApplyTheme(menu, PanelTheme.IsDark);
            button.ContextMenuStrip = menu;
            button.Disposed += (_, _) => menu.Dispose();
        }
        return row;
    }
}
