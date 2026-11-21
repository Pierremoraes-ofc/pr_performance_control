using System;
using System.Collections.Generic;
using System.Drawing;

namespace Master.Models
{
    public enum HudGraphStyle
    {
        SmoothLine = 0,         // Curva Suave (Linhas Spline)
        AreaGradient = 1,       // Área Preenchida com Gradiente
        Bars = 2,               // Barras no Tempo (Histograma)
        Equalizer = 3,          // Equalizador de Níveis por Núcleo (VU Meter)
        DigitalStep = 4,        // Linhas Digitais / Stepped Cyberpunk
        Dots = 5,               // Pontos Luminosos / Scatter
        RadarSpider = 6,        // Radar / Spider Chart (ScottPlot 2D Polar)
        CircleProgress = 7,     // Circle Progress Bar (Radial Gauge Concêntrico)
        HalfGauge = 8,          // Velocímetro / Arco 180° (Half Gauge)
        DonutChart = 9,         // Donut / Ring (Rosca de Sensores)
        Coxcomb = 10,           // Coxcomb / Polar Area (Rosa Polar)
        LinearProgressBar = 11, // Barra de Progresso Linear (Horizontal Moderno)
        VerticalProgressBar = 12,// Barras Verticais de Nível (Torres / Colunas)
        ArcGauge240 = 13,        // Arco Esportivo 240° Cockpit (Speedometer Arc)
        FullCircularGauge = 14, // Mostrador Circular Completo 270°-360° com Ponteiro
        Lollipop = 15,          // Lollipop Plot (Hastes com Marcadores Luminosos ScottPlot)
        PieChart = 16,          // Pizza 360° Fatiada Proporcional
        Waveform = 17,          // Osciloscópio / Onda Simétrica de Sinal
        TextTableConky = 18,    // Tabela de Texto (Estilo Conky Linux)
        DateTimeDigital = 19,   // Relógio Digital & Data com Dia da Semana
        CalendarMonth = 20,     // Calendário Mensal com Dia de Hoje Destacado
        WeatherForecast = 21,   // Previsão do Tempo Multi-Dias com Ícones e Precipitação
        NotesCheatSheet = 22,   // Bloco de Anotações & Teclas de Atalho (Cheat Sheet)
        AsciiLogoNeofetch = 23  // Logo PR Performance em Arte ASCII (Estilo Neofetch)
    }

    public class HudSeriesConfig
    {
        public string SensorId { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string ColorHex { get; set; } = "#00FFCC";
        public float MaxValue { get; set; } = 100f;

        public Color GetColor()
        {
            try
            {
                if (!string.IsNullOrEmpty(ColorHex))
                    return ColorTranslator.FromHtml(ColorHex);
            }
            catch { }
            return Color.FromArgb(0, 255, 204);
        }
    }

    public class HudWidgetConfig
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Title { get; set; } = "Widget";
        public string Category { get; set; } = "CPU"; // CPU, GPU, RAM, Wi-Fi, Ethernet, Discos, Motherboard, Extras
        public List<HudSeriesConfig> Series { get; set; } = new();

        public int X { get; set; } = 100;
        public int Y { get; set; } = 100;
        public int Width { get; set; } = 190;
        public int Height { get; set; } = 85;

        public bool IsReversed { get; set; } = false; // Direção: False = Esquerda -> Direita, True = Direita -> Esquerda
        public bool IsTopMost { get; set; } = true;
        public bool IsFrozen { get; set; } = false; // Congelado (Click-Through: transparente a cliques do mouse)

        public HudGraphStyle GraphStyle { get; set; } = HudGraphStyle.AreaGradient;
        public bool ShowTitle { get; set; } = true;
        public bool ShowLegendBoxes { get; set; } = true;
        public bool ShowLabels { get; set; } = true;
        public bool ShowValues { get; set; } = true;
        public float LineThickness { get; set; } = 1.8f;
        public string ColorTheme { get; set; } = "Neon";
        public string TitleColorHex { get; set; } = "#FFFFFF";

        public Color GetTitleColor()
        {
            try
            {
                if (!string.IsNullOrEmpty(TitleColorHex))
                    return ColorTranslator.FromHtml(TitleColorHex);
            }
            catch { }
            return Color.White;
        }

        public bool BlinkOnPeak { get; set; } = false;
        public float PeakThreshold { get; set; } = 90f;
        public int RefreshIntervalMs { get; set; } = 1000;
        public bool IsEnabled { get; set; } = true;
        public bool FilledArea { get; set; } = true;
        public byte AreaOpacity { get; set; } = 40; // 0 a 255

        // Moldura / Borda Estilo Form
        public bool ShowBorder { get; set; } = false; // Moldura estilo do form principal
        public string BorderColorHex { get; set; } = ""; // Se vazio, herda biblioteca.borderColor
        public int BorderThickness { get; set; } = 1; // Espessura da borda em pixels (1 a 6)
        public byte BorderOpacity { get; set; } = 255; // Opacidade da borda (0 a 255)

        // Efeitos Visuais de Hover, Respiração / Pulso e Mau Contato Elétrico / Glitch
        public bool EnableHoverGlowEffect { get; set; } = false; // Efeito de brilho pulsante ao passar o mouse
        public bool EnableBreathingEffect { get; set; } = false; // Efeito respiração / pulso suave contínuo (50% a 100%)
        public bool EnableBadContactEffect { get; set; } = false; // Efeito de piscar / mau contato elétrico oscilante aleatório
        public int GlowSpeed { get; set; } = 3; // Velocidade do efeito: 1 = Muito Lento (0.5x), 2 = Lento (0.75x), 3 = Normal (1x), 4 = Rápido (1.5x), 5 = Turbo (2.5x)
        public int GlowEffectTarget { get; set; } = 0; // 0 = Ambos (Caixa e Textos), 1 = Apenas Caixa / Borda, 2 = Apenas Textos
        public bool GlowTargetBorder => GlowEffectTarget is 0 or 1;
        public bool GlowTargetText => GlowEffectTarget is 0 or 2;

        public Color GetBorderColor()
        {
            Color baseCol = Master.biblioteca.borderColor;
            if (!string.IsNullOrWhiteSpace(BorderColorHex))
            {
                try { baseCol = ColorTranslator.FromHtml(BorderColorHex); } catch { }
            }
            return Color.FromArgb(BorderOpacity, baseCol);
        }

        // Cor e Exibição de Divisores Horizontais
        public string DividerColorHex { get; set; } = ""; // Se vazio, default discreto (#40FFFFFF)
        public Color GetDividerColor()
        {
            if (!string.IsNullOrWhiteSpace(DividerColorHex))
            {
                try { return ColorTranslator.FromHtml(DividerColorHex); } catch { }
            }
            return Color.FromArgb(50, 255, 255, 255);
        }

        // Posicionamento e Alinhamento das Informações / Legendas de Sensores
        // 0 = Topo (Horizontal), 1 = Esquerda (Vertical), 2 = Direita (Vertical), 3 = Inferior (Horizontal), 4 = Oculto
        public int LegendPosition { get; set; } = 0;
        public bool LegendWrap { get; set; } = true; // Quebra de linha automática para não cortar textos ao redimensionar

        // Posicionamento Individual do Título (Independente da Legenda de Sensores)
        // 0 = Topo Esquerda, 1 = Topo Centro, 2 = Topo Direita, 3 = Esquerda (Coluna), 4 = Direita (Coluna), 5 = Inferior Esquerda, 6 = Inferior Centro, 7 = Inferior Direita, 8 = Junto com os Sensores
        public int TitlePosition { get; set; } = 8;

        // Configurações do Calendário (Módulo EXTRAS)
        public string CalendarHighlightTodayColorHex { get; set; } = "#00E676"; // Cor de destaque do dia de hoje
        public string CalendarWeekendColorHex { get; set; } = "#FF5252"; // Cor dos finais de semana (Sáb/Dom)
        public bool CalendarShowWeekNumbers { get; set; } = false;

        public Color GetCalendarTodayColor()
        {
            if (!string.IsNullOrWhiteSpace(CalendarHighlightTodayColorHex))
            {
                try { return ColorTranslator.FromHtml(CalendarHighlightTodayColorHex); } catch { }
            }
            return Color.FromArgb(0, 230, 118);
        }

        public Color GetCalendarWeekendColor()
        {
            if (!string.IsNullOrWhiteSpace(CalendarWeekendColorHex))
            {
                try { return ColorTranslator.FromHtml(CalendarWeekendColorHex); } catch { }
            }
            return Color.FromArgb(255, 82, 82);
        }

        // Configurações da Previsão do Tempo (Módulo EXTRAS)
        public int WeatherDaysCount { get; set; } = 4; // 1 a 7 dias (padrão 4 dias)
        public string WeatherCity { get; set; } = ""; // Cidade configurada (se vazio, usa IP)
        public bool WeatherShowPrecipitation { get; set; } = true; // Exibir PP % (probabilidade de chuva)
        public bool WeatherShowMinMax { get; set; } = true; // Exibir temp máxima / mínima (ex: 24° / 16°)
        public bool WeatherShowIcons { get; set; } = true; // Exibir ícones climáticos vetoriais
        public string WeatherUnit { get; set; } = "°C"; // °C ou °F

        // Configurações Específicas de Data & Hora (Módulo EXTRAS)
        public bool DateTime24HourFormat { get; set; } = true; // True = 24h (15:24), False = 12h (03:24 PM)
        public bool DateTimeShowSeconds { get; set; } = true; // True = HH:mm:ss, False = HH:mm
        public bool DateTimeStackHourMinute { get; set; } = false; // Quebra de linha empilhando Hora sobre Minuto
        public string DateTimeFontFamily { get; set; } = "Segoe UI";
        public float DateTimeFontSize { get; set; } = 22f;
        public bool DateTimeAutoScaleFont { get; set; } = true; // Auto-escala da fonte conforme o tamanho da caixa
        public bool DateTimeFontBold { get; set; } = true;
        public bool DateTimeFontItalic { get; set; } = false;
        public bool DateTimeFontUnderline { get; set; } = false;
        public bool DateTimeFontStrikeout { get; set; } = false;
        public bool DateTimeForceUpperCase { get; set; } = false; // Forçar todos os textos em caixa alta (MAIÚSCULO)
        public int DateTimeTextAlign { get; set; } = 0; // 0 = Centro, 1 = Esquerda, 2 = Direita
        public int DateTimeLineSpacing { get; set; } = 4;
        public bool DateTimeShowTime { get; set; } = true;
        public bool DateTimeShowDayOfWeek { get; set; } = true;
        public bool DateTimeShowDate { get; set; } = true;

        // Configurações Específicas do Radar / Spider Chart (ScottPlot Style)
        public int RadarSides { get; set; } = 0; // 0 = Auto (por sensores), 3 = Triângulo, 4 = Quadrado, 5 = Pentágono, 6 = Hexágono, 7 = Heptágono, 8 = Octógono, 12 = Círculo Polar
        public float RadarRotationAngle { get; set; } = 0f; // 0° a 360° de rotação geral
        public float RadarSeriesAngleOffset { get; set; } = 15f; // Rotação/defasagem entre séries sobrepostas
        public bool RadarSeparateSeriesRotation { get; set; } = true; // Ativa a rotação entre séries para evitar sobreposição total

        // Configurações de Gauges Circulares & Circle Progress (ScottPlot RadialGauge Style)
        public float GaugeStartAngle { get; set; } = 270f; // 270° = Topo/Norte, 0° = Leste, 90° = Sul, 180° = Oeste
        public float GaugeSweepAngle { get; set; } = 360f; // 360° = Completo, 270° = 3/4, 240° = Cockpit, 180° = Semi-círculo
        public bool GaugeClockwise { get; set; } = true; // Sentido Horário (true) vs Anti-horário (false)
        public int GaugeMode { get; set; } = 0; // 0 = Anéis Concêntricos, 1 = Anel Único com Média
        public float GaugeSpaceFraction { get; set; } = 0.25f; // Espaçamento entre anéis (0.1f compacto, 0.25f padrão, 0.45f amplo)
        public bool GaugeShowNeedle { get; set; } = true; // Exibir agulha/ponteiro (Gauges / Velocímetros)
        public bool GaugeShowTicks { get; set; } = true; // Exibir graduações / marcas de escala

        // Configurações de Barras de Progresso Lineares & Verticais
        public bool BarRoundedCorners { get; set; } = true; // Cantos arredondados modernos (true) vs Retos (false)
        public bool BarShowMarkers { get; set; } = true; // Marcadores de 25%, 50%, 75%
        public bool BarShowInnerValues { get; set; } = true; // Exibir texto percentual dentro da barra
        public int BarLayoutMode { get; set; } = 0; // 0 = Paralelo por sensor, 1 = Barra Única de Média, 2 = Empilhado (Stacked 100%)
        public int BarSegments { get; set; } = 0; // 0 = Barra contínua sólida, 8, 12, 16, 24 = Blocos segmentados estilo VU
        public bool BarShowPeakHold { get; set; } = true; // Marcador de pico (Peak Hold)

        // Configurações de Lollipop Plot (ScottPlot Lollipop)
        public int LollipopMarkerSize { get; set; } = 7; // Diâmetro do marcador em pixels (4 = Pequeno, 7 = Médio, 10 = Grande)
        public int LollipopOrientation { get; set; } = 0; // 0 = Vertical, 1 = Horizontal
        public bool LollipopGlowingMarker { get; set; } = true; // Aura luminosa no topo do marcador

        // Configurações de Donut / Pie / Coxcomb
        public float DonutHoleFraction { get; set; } = 0.50f; // Fração do furo central (0.0f = Pie completo, 0.5f = Donut, 0.75f = Anel fino)
        public float PieRotationAngle { get; set; } = 0f; // 0° a 360° de rotação da primeira fatia

        // Configurações de Curvas, Áreas & Waveform
        public float SplineTension { get; set; } = 0.35f; // 0.1f = Reta, 0.35f = Suave, 0.55f = Alta fluidez
        public bool ShowVertexDots { get; set; } = false; // Exibir pontos luminosos nos vértices da linha

        // Configurações do Formato de Texto Conky (Linux Style)
        public string TextFontFamily { get; set; } = "Segoe UI"; // Segoe UI, Consolas, Cascadia Code, Source Code Pro, Arial
        public float TextFontSize { get; set; } = 9.5f; // Tamanho da fonte
        public bool TextAutoScaleFont { get; set; } = false; // Auto-escala da fonte conforme tamanho da caixa
        public bool TextFontStyleBold { get; set; } = false; // Negrito
        public bool TextFontItalic { get; set; } = false; // Itálico
        public bool TextFontUnderline { get; set; } = false; // Sublinhado
        public bool TextFontStrikeout { get; set; } = false; // Tachado
        public bool TextForceUpperCase { get; set; } = false; // Forçar todos os textos em caixa alta (MAIÚSCULO)
        public string TextLabelColorHex { get; set; } = "#80D8FF"; // Cor dos rótulos à esquerda (Azul claro estilo Conky)
        public string TextValueColorHex { get; set; } = "#FFFFFF"; // Cor dos valores à direita
        public bool TextUseSeriesColors { get; set; } = true; // Se true, o valor usa a cor individual de cada sensor
        public bool TextShowDividers { get; set; } = true; // Exibir divisores horizontais discretos (estilo conky)
        public int TextLineSpacing { get; set; } = 4; // Espaçamento vertical entre linhas (pixels)
        public int TextValueAlign { get; set; } = 0; // 0 = Direita (Alinhamento em colunas), 1 = Esquerda

        // Configurações de Bloco de Notas / Atalhos (Cheat Sheet)
        public int NotesDisplayMode { get; set; } = 0; // 0 = Tabela 2 Colunas (Atalhos / De-Para), 1 = Bloco de Texto Completo
        public string NotesRawText { get; set; } = "Win + D = Mostrar Área de Trabalho\nCtrl + Shift + Esc = Gerenciador de Tarefas\nWin + E = Explorador de Arquivos\nAlt + Tab = Alternar Janelas Abertas\nWin + V = Histórico da Área de Transferência";
        public string NotesLeftColorHex { get; set; } = "#00E5FF"; // Cor das Teclas / Coluna Esquerda
        public string NotesRightColorHex { get; set; } = "#FFFFFF"; // Cor das Ações / Coluna Direita

        public Color GetNotesLeftColor()
        {
            if (!string.IsNullOrWhiteSpace(NotesLeftColorHex))
            {
                try { return ColorTranslator.FromHtml(NotesLeftColorHex); } catch { }
            }
            return Color.FromArgb(0, 230, 255);
        }

        public Color GetNotesRightColor()
        {
            if (!string.IsNullOrWhiteSpace(NotesRightColorHex))
            {
                try { return ColorTranslator.FromHtml(NotesRightColorHex); } catch { }
            }
            return Color.White;
        }

        // Configurações do Logo PR Performance (Arte ASCII)
        public bool ShowAsciiLogoHeader { get; set; } = false; // Exibir logo ASCII no cabeçalho
        public int AsciiLogoVariant { get; set; } = 0; // 0 = Neofetch Clássico, 1 = Bloco Cyber, 2 = Compacto
    }
}
