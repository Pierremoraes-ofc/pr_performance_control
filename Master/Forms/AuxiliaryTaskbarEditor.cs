using FontAwesome.Sharp;
using Master.Controls;
using Master.Models;
using Master.Services;
using Display = Master.Models.AuxiliaryTaskbarDisplay;
using Kind = Master.Models.AuxiliaryTaskbarItemKind;

namespace Master.Forms;

internal sealed partial class AuxiliaryTaskbarEditor : UserControl
{
    internal const int SideWidth = 480;
    private const int LeftField = 12, RightField = 232, FieldWidth = 208;
    private readonly Panel _body = new() { Dock = DockStyle.Fill };
    private readonly Panel _header = new() { Dock = DockStyle.Fill };
    private readonly TableLayoutPanel _tabs = new() { Dock = DockStyle.Fill, RowCount = 1, Padding = new Padding(6, 4, 6, 4) };
    private readonly Panel _footer = new() { Dock = DockStyle.Fill };
    private readonly Label _title = new() { Dock = DockStyle.Fill, Padding = new Padding(10, 0, 6, 0), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
    private readonly ToolTip _iconTips = new();
    private readonly Action<AuxiliaryTaskbarConfig> _save;
    private readonly Action _close;
    private AuxiliaryTaskbarConfig Draft { get; }
    private int _selectedItem;
    private int _itemPosition;
    private Kind _newKind = Kind.Sensor;
    private sealed record Choice<T>(T Value, string Name) { public override string ToString() => Name; }
    private sealed record ItemRow(int Index, bool AlignEnd, int Position, string Label)
    {
        public override string ToString() => Label;
    }

    internal AuxiliaryTaskbarEditor(AuxiliaryTaskbarConfig source, Action<AuxiliaryTaskbarConfig> save, Action close)
    {
        Draft = Clone(source);
        _save = save;
        _close = close;
        AutoScaleMode = AutoScaleMode.None;
        Size = new Size(SideWidth, 430);
        var exit = new IconButton
        {
            Dock = DockStyle.Right, Width = 29, FlatStyle = FlatStyle.Flat, IconChar = IconChar.Times,
            IconSize = 13, Cursor = Cursors.Hand, AccessibleName = "Fechar configurações da barra auxiliar"
        };
        exit.Click += (_, _) => _close();
        _header.Controls.AddRange([_title, exit]);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 39));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 43));
        Control[] rows = [_header, _tabs, _body, _footer];
        for (int i = 0; i < rows.Length; i++)
        {
            rows[i].Margin = Padding.Empty;
            layout.Controls.Add(rows[i], 0, i);
        }
        Controls.Add(layout);
        ShowBar();
    }

    internal void ApplyTheme() => PanelTheme.Apply(this);

    private void ShowBar(int selectedTab = 0)
    {
        _title.Text = $"CONFIGURAÇÕES DA BARRA  ·  {Draft.Name}";
        SetFooter("Cancelar", _close, "Salvar e aplicar", () =>
        {
            if (!string.IsNullOrWhiteSpace(Draft.Name))
            {
                Draft.Name = Draft.Name.Trim();
                _save(Draft);
            }
            else
            {
                ShowBar();
                _body.Controls.Find("BarName", true).FirstOrDefault()?.Focus();
            }
        });
        Tabs(selectedTab, ("Posição", PositionFields), ("Aparência e efeitos", AppearanceFields), ("Itens e menus", ItemList));
    }

    private void PositionFields(Control page)
    {
        var name = new TextBox { Name = "BarName", Text = Draft.Name, MaxLength = 70 };
        name.TextChanged += (_, _) => Draft.Name = name.Text;
        Field(page, "Nome", name, LeftField, 7, FieldWidth);
        var monitors = Screen.AllScreens.Select((screen, index) => new Choice<string>(screen.DeviceName,
            $"Tela {index + 1} · {screen.Bounds.Width} × {screen.Bounds.Height}")).ToList();
        monitors.Insert(0, new("", "Tela principal"));
        if (!monitors.Any(option => option.Value == Draft.Monitor)) monitors.Add(new(Draft.Monitor, "Tela desconectada"));
        Drop(page, "Monitor", RightField, 7, monitors, Draft.Monitor, value => Draft.Monitor = value, FieldWidth);
        Drop(page, "Borda da tela", LeftField, 57,
            [new(ShortcutBarEdge.Top, "Superior"), new(ShortcutBarEdge.Right, "Direita"),
             new(ShortcutBarEdge.Bottom, "Inferior"), new(ShortcutBarEdge.Left, "Esquerda")], Draft.Edge, value => Draft.Edge = value, FieldWidth);
        Drop(page, "Alinhamento da barra", RightField, 57,
            [new(ShortcutBarAlignment.Start, "Início"), new(ShortcutBarAlignment.Center, "Centro"), new(ShortcutBarAlignment.End, "Fim")],
            Draft.Alignment, value => Draft.Alignment = value, FieldWidth);
        Number(page, "Comprimento (%)", LeftField, 107, 15, 100, Draft.LengthPercent, value => Draft.LengthPercent = value);
        Number(page, "Espessura (px)", RightField, 107, 28, 220, Draft.Thickness, value => Draft.Thickness = value);
        Drop(page, "Alinhamento dos menus", LeftField, 157,
            [new(AuxiliaryTaskbarPopupAlignment.Start, "Esquerda / acima"), new(AuxiliaryTaskbarPopupAlignment.Center, "Centro"),
             new(AuxiliaryTaskbarPopupAlignment.End, "Direita / abaixo")], Draft.PopupAlignment, value => Draft.PopupAlignment = value, FieldWidth);
        Number(page, "Largura dos menus (px)", LeftField, 207, 200, 680, Draft.MenuWidth, value => Draft.MenuWidth = value);
        Number(page, "Altura máxima dos menus (px)", RightField, 207, 100, 800, Draft.MenuHeight, value => Draft.MenuHeight = value);
        Check(page, "Sempre no topo", LeftField, 255, Draft.TopMost, value => Draft.TopMost = value, 428);
        Check(page, "Reservar espaço para a barra", LeftField, 280, Draft.ReserveWorkArea, value => Draft.ReserveWorkArea = value, 428);
        Check(page, "Abrir menus ao passar o mouse", LeftField, 305, Draft.OpenMenusOnHover, value => Draft.OpenMenusOnHover = value, 428);
        Check(page, "Detectar jogos do Steam e Epic", LeftField, 330, Draft.DiscoverGames, value => Draft.DiscoverGames = value, 428);
    }

    private void AppearanceFields(Control page)
    {
        Number(page, "Tamanho dos ícones (px)", LeftField, 7, 12, 64, Draft.IconSize, value => Draft.IconSize = value);
        Number(page, "Tamanho da fonte (pt)", RightField, 7, 8, 28, Draft.FontSize, value => Draft.FontSize = value);
        Check(page, "Mostrar nomes dos itens por padrão", LeftField, 57, Draft.ShowLabels, value => Draft.ShowLabels = value);
        Number(page, "Opacidade (%)", LeftField, 87, 30, 100, Draft.OpacityPercent, value => Draft.OpacityPercent = value);
        Drop(page, "Acabamento do fundo", RightField, 87,
            [new(0, "Sólido"), new(1, "Gradiente"), new(2, "Gradiente translúcido"), new(3, "Vidro Aero"),
             new(4, "Acrílico"), new(5, "Mica"), new(6, "Vidro fosco")], Draft.GlassStyle, value => Draft.GlassStyle = value, FieldWidth);
        Number(page, "Intensidade do vidro (%)", LeftField, 137, 1, 100, Draft.GlassBlur, value => Draft.GlassBlur = value);
        ColorButton(page, "Tom do vidro", RightField, 159, FieldWidth, Draft.GlassTint, value => Draft.GlassTint = value);
        ColorButton(page, "Fundo", LeftField, 197, 99, Draft.Background, value => Draft.Background = value);
        ColorButton(page, "Texto padrão", 119, 197, 101, Draft.Foreground, value => Draft.Foreground = value);
        ColorButton(page, "Ícones padrão", RightField, 197, 101, Draft.IconColor, value => Draft.IconColor = value);
        ColorButton(page, "Destaque", 341, 197, 99, Draft.Accent, value => Draft.Accent = value);
        ColorButton(page, "Borda", LeftField, 231, 99, Draft.BorderColor, value => Draft.BorderColor = value);
        Button(page, "Restaurar cores de ícones e borda", 119, 231, 321, () =>
        {
            Draft.IconColor = Draft.BorderColor = null;
            ShowBar(1);
        });
        Number(page, "Espessura das linhas nos menus (px)", LeftField, 269, 1, 6,
            Draft.MenuChartLineWidth, value => Draft.MenuChartLineWidth = value);
        EffectsFields(page, Draft.Effects, 325, bar: true);
    }

    private void ItemList(Control page)
    {
        var kinds = Enum.GetValues<Kind>().Select(kind => new Choice<Kind>(kind, AuxiliaryTaskbarCatalog.Label(kind)));
        var combo = Drop(page, "Tipo de item", LeftField, 7, kinds, _newKind, kind => _newKind = kind, 276);
        Button(page, "Adicionar", 298, 29, 142, () =>
        {
            if (combo.SelectedItem is not Choice<Kind> choice) return;
            var item = AuxiliaryTaskbarCatalog.Item(choice.Value);
            if (item.Kind == Kind.Sensor) item.Value = "cpu_total";
            if (item.Kind == Kind.Widget) item.Value = JsonConfigService.Settings.HudWidgets.FirstOrDefault()?.Id ?? "";
            if (item.Kind == Kind.WindowsControl) item.Action = DesktopCardAction.Settings;
            _itemPosition = LastPosition(item.AlignEnd, -1);
            ShowItem(item, -1);
        });
        var items = new ListBox { Bounds = new Rectangle(LeftField, 66, 428, 193), IntegralHeight = false };
        page.Controls.Add(items);
        StyleList(items);
        items.DoubleClick += (_, _) => Edit();
        Button(page, "Editar", LeftField, 269, 99, Edit);
        var earlier = Button(page, "Antecipar", 232, 269, 99);
        var later = Button(page, "Adiar", 341, 269, 99);
        earlier.Click += (_, _) => Move(-1);
        later.Click += (_, _) => Move(1);
        Button(page, "Remover", 120, 269, 99, () =>
        {
            if (items.SelectedItem is not ItemRow row) return;
            Draft.Items.RemoveAt(row.Index);
            RefreshItems(Math.Min(row.Index, Draft.Items.Count - 1));
        });
        items.SelectedIndexChanged += (_, _) => UpdateSelection();
        RefreshItems(_selectedItem);

        void Edit()
        {
            if (items.SelectedItem is not ItemRow row) return;
            _itemPosition = row.Position;
            ShowItem(Clone(Draft.Items[row.Index]), row.Index);
        }

        void RefreshItems(int selected)
        {
            int start = 0, end = 0;
            var rows = Draft.Items.Select((item, index) => (item, index)).OrderBy(entry => entry.item.AlignEnd)
                .Select(entry =>
                {
                    int position = entry.item.AlignEnd ? ++end : ++start;
                    return new ItemRow(entry.index, entry.item.AlignEnd, position, $"{SideName(entry.item.AlignEnd)} {position}  ·  {entry.item.Name}");
                }).ToArray();
            RefreshList(items, rows, Array.FindIndex(rows, row => row.Index == selected));
            UpdateSelection();
        }

        void UpdateSelection()
        {
            var row = items.SelectedItem as ItemRow;
            _selectedItem = row?.Index ?? -1;
            earlier.Enabled = row != null && row.Position > 1;
            later.Enabled = row != null && row.Position < LastPosition(row.AlignEnd, row.Index);
        }

        void Move(int step)
        {
            if (items.SelectedItem is not ItemRow row) return;
            int adjacent = items.SelectedIndex + step;
            if (adjacent < 0 || adjacent >= items.Items.Count || items.Items[adjacent] is not ItemRow target || row.AlignEnd != target.AlignEnd) return;
            (Draft.Items[row.Index], Draft.Items[target.Index]) = (Draft.Items[target.Index], Draft.Items[row.Index]);
            RefreshItems(target.Index);
        }
    }

    private void ShowItem(AuxiliaryTaskbarItem item, int index, int selectedTab = 0)
    {
        _title.Text = $"CONFIGURAÇÕES DO ITEM  ·  {AuxiliaryTaskbarCatalog.Label(item.Kind)}";
        SetFooter("Voltar", () => ShowBar(2), "Aplicar item", () =>
        {
            if (item.Kind == Kind.Widget && AuxiliaryTaskbarCatalog.Widget(item) == null)
            {
                MessageBox.Show(this, "Selecione um widget do perfil ativo.", "Item da barra", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (item.Kind == Kind.Shortcut && !AuxiliaryTaskbarApps.IsLaunchable(item.Value))
            {
                MessageBox.Show(this, "Escolha um aplicativo, arquivo, pasta ou endereço HTTP(S) válido.", "Atalho", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            item.Name = string.IsNullOrWhiteSpace(item.Name) ? AuxiliaryTaskbarCatalog.Label(item.Kind) : item.Name.Trim();
            if (index >= 0) Draft.Items.RemoveAt(index);
            var side = Draft.Items.Select((other, position) => (other, position))
                .Where(entry => entry.other.AlignEnd == item.AlignEnd).Select(entry => entry.position).ToArray();
            int position = Math.Clamp(_itemPosition - 1, 0, side.Length);
            _selectedItem = position < side.Length ? side[position] : side.Length > 0 ? side[^1] + 1 : Draft.Items.Count;
            Draft.Items.Insert(_selectedItem, item);
            ShowBar(2);
        });
        List<(string Name, Action<Control> Build)> tabs =
        [
            ("Exibição", page => ItemFields(page, item, index)),
            ("Cores e efeitos", page => ItemAppearance(page, item, index)),
            ("Ícones", page => IconGallery(page, item, index))
        ];
        if (AuxiliaryTaskbarCatalog.UsesLinks(item.Kind)) tabs.Add(("Atalhos", page => ItemLinks(page, item)));
        Tabs(selectedTab, tabs.ToArray());
    }

    private void ItemFields(Control page, AuxiliaryTaskbarItem item, int index)
    {
        var name = new TextBox { Text = item.Name, MaxLength = 70 };
        name.TextChanged += (_, _) => item.Name = name.Text;
        Field(page, "Nome", name, LeftField, 7, FieldWidth);
        Drop(page, "Alinhamento do item", RightField, 7, [new(false, SideName(false)), new(true, SideName(true))],
            item.AlignEnd, value =>
            {
                item.AlignEnd = value;
                _itemPosition = LastPosition(value, index);
                RefreshOptions();
            }, FieldWidth);
        Number(page, "Posição no lado (1 = junto à borda)", LeftField, 57, 1, LastPosition(item.AlignEnd, index),
            _itemPosition, value => _itemPosition = value);
        int y = 107;
        switch (item.Kind)
        {
            case Kind.Sensor:
                var sensors = HardwareMonitorService.Instance.RegisteredSensors.OrderBy(sensor => sensor.Category).ThenBy(sensor => sensor.Name)
                    .Select(sensor => new Choice<string>(sensor.Id, $"{sensor.Category} · {sensor.Name} ({sensor.Unit})")).ToList();
                if (!string.IsNullOrEmpty(item.Value) && !sensors.Any(sensor => sensor.Value == item.Value)) sensors.Insert(0, new(item.Value, item.Value));
                Drop(page, "Sensor de referência", LeftField, y, sensors, item.Value, value => ChangeSource(value), 428);
                y += 50;
                break;
            case Kind.Widget:
                var widgets = JsonConfigService.Settings.HudWidgets.Select(widget => new Choice<string>(widget.Id, widget.Title)).ToList();
                if (!widgets.Any(widget => widget.Value == item.Value)) widgets.Insert(0, new(item.Value, "Selecione um widget"));
                Drop(page, "Widget do perfil ativo", LeftField, y, widgets, item.Value, value => ChangeSource(value), 428);
                y += 50;
                break;
            case Kind.WindowsControl:
                var actions = WindowsCardActions.Catalog.Where(action => action.Action != DesktopCardAction.Shortcut)
                    .Select(action => new Choice<DesktopCardAction>(action.Action, $"{action.Group} · {action.Title}"));
                Drop(page, "Controle", LeftField, y, actions, item.Action, action =>
                {
                    item.Action = action;
                    ResetPresentation();
                }, 428);
                y += 50;
                break;
            case Kind.Weather:
                var city = new TextBox { Text = item.Value, MaxLength = 100, PlaceholderText = "Vazio para localização automática" };
                city.TextChanged += (_, _) => item.Value = city.Text.Trim();
                Field(page, "Cidade", city, LeftField, y, 428);
                y += 50;
                break;
            case Kind.Shortcut:
                var target = new TextBox { Text = item.Value, MaxLength = 2048 };
                target.TextChanged += (_, _) => item.Value = target.Text.Trim().Trim('"');
                Field(page, "Destino", target, LeftField, y, 283);
                Button(page, "Escolher destino", 306, y + 21, 134, () =>
                {
                    if (EditLink(this, new ShortcutBarItem { Name = item.Name, Target = item.Value }) is not { } link) return;
                    name.Text = link.Name;
                    target.Text = link.Target;
                });
                y += 50;
                break;
        }
        var modes = DisplayModes(item);
        if (!modes.Any(mode => mode.Value == item.Display)) item.Display = Display.Default;
        Drop(page, "Mostrar na barra", LeftField, y, modes, item.Display, value =>
        {
            item.Display = value;
            RefreshOptions();
        }, FieldWidth);
        var display = AuxiliaryTaskbarCatalog.Display(item);
        if (display is Display.Line or Display.Bars or Display.Widget or Display.AudioWave)
            Number(page, "Largura do item (px)", RightField, y, 50, 420, item.DisplayWidth, value => item.DisplayWidth = value);
        y += 50;

        var metrics = AuxiliaryTaskbarMetrics.Choices(item);
        if (metrics.Count > 0 && display is Display.Default or Display.Value or Display.Line or Display.Bars)
        {
            var options = new List<Choice<string>> { new("", "Leitura padrão") };
            options.AddRange(metrics.Select(metric => new Choice<string>(metric.Id, $"{metric.Name}{(metric.Unit.Length > 0 ? $" ({metric.Unit})" : "")}")));
            if (!options.Any(option => option.Value == item.Metric)) options.Add(new(item.Metric, item.Metric));
            Drop(page, "Dado exibido", LeftField, y, options, item.Metric, value => item.Metric = value, 428);
            y += 50;
        }
        if (display is not (Display.Icon or Display.MediaControls or Display.AudioWave))
        {
            if (display != Display.Label)
                Drop(page, "Nome no item", LeftField, y, VisibilityChoices(), item.ShowName, value => item.ShowName = value, FieldWidth);
            if (display is not (Display.Image or Display.Widget))
                Drop(page, "Ícone no item", RightField, y, VisibilityChoices(), item.ShowIcon, value => item.ShowIcon = value, FieldWidth);
            y += 52;
        }
        if (display == Display.AudioWave) WaveFields(page, item, index, y);
        if (item.Kind == Kind.MediaPlayer || AuxiliaryTaskbarCatalog.Widget(item)?.GraphStyle == HudGraphStyle.MediaPlayer)
        {
            bool playingOnly = item.MediaOnlyWhilePlaying ?? AuxiliaryTaskbarCatalog.Widget(item)?.MediaOnlyWhilePlaying ?? false;
            Check(page, "Exibir o item apenas durante a reprodução", LeftField, y, playingOnly, value => item.MediaOnlyWhilePlaying = value);
        }

        void ChangeSource(string value)
        {
            item.Value = value;
            ResetPresentation();
        }
        void ResetPresentation()
        {
            item.Metric = "";
            RefreshOptions();
        }
        void RefreshOptions()
        {
            BeginInvoke(() =>
            {
                if (!IsDisposed && !page.IsDisposed) ShowItem(item, index);
            });
        }
    }

    private int LastPosition(bool alignEnd, int editingIndex) =>
        1 + Draft.Items.Where((item, index) => index != editingIndex && item.AlignEnd == alignEnd).Count();

    private string SideName(bool alignEnd) => Draft.Edge is ShortcutBarEdge.Left or ShortcutBarEdge.Right
        ? (alignEnd ? "Abaixo" : "Acima")
        : (alignEnd ? "Direita" : "Esquerda");

    private static Choice<bool?>[] VisibilityChoices() => [new(null, "Padrão"), new(true, "Sempre mostrar"), new(false, "Ocultar")];

    private static List<Choice<Display>> DisplayModes(AuxiliaryTaskbarItem item)
    {
        var modes = new List<Choice<Display>>
        {
            new(Display.Default, "Padrão do item"), new(Display.Label, "Nome"), new(Display.Icon, "Apenas ícone"),
            new(Display.Image, "Imagem")
        };
        var style = AuxiliaryTaskbarCatalog.Widget(item)?.GraphStyle;
        bool slider = item.Kind == Kind.WindowsControl && WindowsCardActions.Describe(item.Action).Interaction == CardInteraction.Slider;
        if (item.Kind is Kind.Sensor or Kind.Battery or Kind.Weather || slider ||
            item.Kind == Kind.Widget && AuxiliaryTaskbarMetrics.Choices(item).Count > 0)
            modes.AddRange([new(Display.Value, "Valor"), new(Display.Line, "Gráfico de linha"), new(Display.Bars, "Gráfico de barras")]);
        if (item.Kind == Kind.Clock) modes.Add(new(Display.Value, "Data ou hora"));
        if (item.Kind == Kind.MediaPlayer || style == HudGraphStyle.MediaPlayer)
            modes.AddRange([new(Display.MediaControls, "Só controles de mídia"), new(Display.Value, "Faixa em reprodução")]);
        if (item.Kind == Kind.AudioWave || style == HudGraphStyle.AudioWave)
            modes.Add(new(Display.AudioWave, "Onda de áudio"));
        if (item.Kind == Kind.Widget && style.HasValue && style is not (HudGraphStyle.MediaPlayer or HudGraphStyle.AudioWave))
            modes.Add(new(Display.Widget, "Visual do widget"));
        return modes.DistinctBy(mode => mode.Value).ToList();
    }

    private void WaveFields(Control page, AuxiliaryTaskbarItem item, int index, int y)
    {
        var linked = AuxiliaryTaskbarCatalog.Widget(item);
        if (linked != null)
        {
            Check(page, "Usar os ajustes da Barra Wave do perfil", LeftField, y, item.WaveSettings == null, inherit =>
            {
                item.WaveSettings = inherit ? null : Clone(linked);
                ShowItem(item, index);
            });
            y += 31;
            if (item.WaveSettings == null) return;
        }
        var wave = item.WaveSettings ??= new HudWidgetConfig();
        Number(page, "Graves (%)", LeftField, y, 0, 200, wave.AudioWaveBassGain, value => wave.AudioWaveBassGain = value);
        Number(page, "Médios (%)", RightField, y, 0, 200, wave.AudioWaveMidGain, value => wave.AudioWaveMidGain = value);
        Number(page, "Agudos (%)", LeftField, y + 50, 0, 200, wave.AudioWaveTrebleGain, value => wave.AudioWaveTrebleGain = value);
        Number(page, "Gate (dB)", RightField, y + 50, HudWidgetConfig.MinAudioWaveGateDb, HudWidgetConfig.MaxAudioWaveGateDb,
            wave.AudioWaveGateDb, value => wave.AudioWaveGateDb = value);
        Number(page, "Espessura das barras (px)", LeftField, y + 100, 1, HudWidgetConfig.MaxAudioWaveBarWidth,
            wave.AudioWaveBarWidth, value => wave.AudioWaveBarWidth = value);
    }

    private void ItemLinks(Control page, AuxiliaryTaskbarItem item)
    {
        var list = new ListBox { Bounds = new Rectangle(LeftField, 10, 428, 211), IntegralHeight = false };
        page.Controls.Add(list);
        StyleList(list);
        RefreshList(list, item.Links, 0);
        Button(page, "Adicionar", LeftField, 231, 100, () =>
        {
            if (EditLink(this, new ShortcutBarItem()) is not { } link) return;
            item.Links.Add(link);
            RefreshList(list, item.Links, item.Links.Count - 1);
        });
        Button(page, "Editar", 121, 231, 100, () =>
        {
            int index = list.SelectedIndex;
            if (index < 0 || EditLink(this, item.Links[index]) is not { } link) return;
            item.Links[index] = link;
            RefreshList(list, item.Links, index);
        });
        Button(page, "Remover", 231, 231, 100, () => UpdateList(list, item.Links, -2));
        Button(page, "Subir", 120, 266, 100, () => UpdateList(list, item.Links, -1));
        Button(page, "Descer", 231, 266, 100, () => UpdateList(list, item.Links, 1));
    }

    private void ItemAppearance(Control page, AuxiliaryTaskbarItem item, int index)
    {
        ColorButton(page, "Ícone", LeftField, 11, 130, item.IconColor, value => item.IconColor = value);
        ColorButton(page, "Texto", 155, 11, 130, item.TextColor, value => item.TextColor = value);
        ColorButton(page, "Gráfico / onda", 298, 11, 142, item.ChartColor, value => item.ChartColor = value);
        Button(page, "Herdar cores da barra", LeftField, 45, 209, () =>
        {
            item.IconColor = item.TextColor = item.ChartColor = null;
            ShowItem(item, index, 1);
        });
        EffectsFields(page, item.Effects, 86, bar: false);
    }

    private static void EffectsFields(Control page, AuxiliaryTaskbarEffects config, int y, bool bar)
    {
        var targets = bar
            ? new[] { (HudEffectTarget.Background, "Fundo"), (HudEffectTarget.Border, "Borda") }
            : new[] { (HudEffectTarget.Icon, "Ícone"), (HudEffectTarget.Text, "Texto"), (HudEffectTarget.Chart, "Gráfico / onda") };
        var options = new List<Choice<HudEffectTarget>> { new(0, "Desligado") };
        for (int flags = 1; flags < 1 << targets.Length; flags++)
        {
            var active = targets.Where((_, index) => (flags & (1 << index)) != 0).ToArray();
            options.Add(new(active.Aggregate((HudEffectTarget)0, (combined, target) => combined | target.Item1),
                string.Join(" e ", active.Select(target => target.Item2))));
        }
        Drop(page, "Brilho ao passar o mouse", LeftField, y, options, config.Glow, value => config.Glow = value, FieldWidth);
        Drop(page, "Pulsação", RightField, y, options, config.Pulse, value => config.Pulse = value, FieldWidth);
        Drop(page, "Piscar / mau contato", LeftField, y + 50, options, config.Flicker, value => config.Flicker = value, FieldWidth);
        Number(page, "Velocidade dos efeitos (1–5)", RightField, y + 50, 1, 5, config.Speed, value => config.Speed = value);
        Number(page, "Intervalo da pulsação (s)", LeftField, y + 100, 0, 3659, config.PulseSeconds ?? 0,
            value => config.PulseSeconds = value == 0 ? null : value);
        Number(page, "Intervalo do piscar (s)", RightField, y + 100, 0, 3659, config.FlickerSeconds ?? 0,
            value => config.FlickerSeconds = value == 0 ? null : value);
        Check(page, "Variar o intervalo do piscar", LeftField, y + 151, config.RandomizeFlicker, value => config.RandomizeFlicker = value);
    }

    private void Tabs(int selected, params (string Name, Action<Control> Build)[] pages)
    {
        DisposeChildren(_tabs);
        _tabs.ColumnStyles.Clear();
        _tabs.ColumnCount = pages.Length;
        for (int index = 0; index < pages.Length; index++)
        {
            int tab = index;
            _tabs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, TextRenderer.MeasureText(pages[index].Name, Font).Width + 26));
            var choice = new Button
            {
                Dock = DockStyle.Fill, Margin = new Padding(0, 0, 3, 0), Text = pages[index].Name, AutoEllipsis = false
            };
            choice.Click += (_, _) => Tabs(tab, pages);
            _tabs.Controls.Add(choice, index, 0);
            if (selected == index) choice.Tag = "theme-primary";
        }
        DisposeChildren(_body);
        var scroll = new ThemedScrollPanel();
        var content = scroll.Content;
        content.Width = SideWidth - 12;
        pages[selected].Build(content);
        content.Height = content.Controls.Cast<Control>().Select(control => control.Bottom).DefaultIfEmpty(0).Max() + 14;
        _body.Controls.Add(scroll);
        scroll.SetOffset(0);
        ApplyTheme();
    }

    private void SetFooter(string cancel, Action onCancel, string apply, Action onApply)
    {
        DisposeChildren(_footer);
        Button(_footer, cancel, 10, 6, 112, onCancel);
        Button(_footer, apply, SideWidth - 158, 6, 148, onApply).Tag = "theme-primary";
    }

    private static void DisposeChildren(Control parent)
    {
        foreach (Control child in parent.Controls.Cast<Control>().ToArray()) child.Dispose();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _iconTips.Dispose();
        base.Dispose(disposing);
    }
}
