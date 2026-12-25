using FontAwesome.Sharp;
using Master.Controls;
using Master.Models;
using Master.Services;
using Kind = Master.Models.AuxiliaryTaskbarItemKind;

namespace Master.Forms;

internal sealed partial class AuxiliaryTaskbarForm
{
    private sealed record MenuEntry(string Name, Action? Run = null, IconChar Icon = IconChar.InfoCircle, ShortcutBarItem? Link = null);

    private async Task OpenItem(AuxiliaryTaskbarItem item, Control anchor, int request)
    {
        switch (item.Kind)
        {
            case Kind.Start:
                _popup?.Close();
                WindowsCardActions.OpenStartMenu();
                break;
            case Kind.Shortcut:
                AuxiliaryTaskbarApps.Open(new ShortcutBarItem { Name = item.Name, Target = item.Value });
                break;
            case Kind.Favorites:
            case Kind.Menu:
                ShowMenu(anchor, item.Name, Links(item.Links, "Adicione atalhos ao menu nas configurações.", IconChar.Star), true);
                break;
            case Kind.Recent:
                var recent = Links(AuxiliaryTaskbarApps.Recent, "O histórico começa com os aplicativos usados a partir de agora.", IconChar.History).ToList();
                if (AuxiliaryTaskbarApps.Recent.Count > 0)
                    recent.Add(new MenuEntry("Limpar histórico", AuxiliaryTaskbarApps.ClearRecent, IconChar.Trash));
                ShowMenu(anchor, item.Name, recent, true);
                break;
            case Kind.InstalledApps:
                ShowMenu(anchor, item.Name, Links(WindowsInstalledApps.List(), "O Windows não retornou aplicativos.", IconChar.ThLarge), true);
                break;
            case Kind.Games:
                var found = _config.DiscoverGames ? await AuxiliaryTaskbarApps.DiscoverGamesAsync() : [];
                if (IsDisposed || anchor.IsDisposed || request != _menuRequest) break;
                var games = item.Links.Concat(found).DistinctBy(game => game.Target, StringComparer.OrdinalIgnoreCase)
                    .OrderBy(game => game.Name, StringComparer.CurrentCultureIgnoreCase);
                ShowMenu(anchor, item.Name, Links(games, "Adicione jogos manualmente ou habilite a detecção de Steam e Epic.", IconChar.Gamepad), true);
                break;
            case Kind.Windows:
                var windows = AuxiliaryTaskbarApps.ListWindows();
                ShowMenu(anchor, item.Name, windows.Count == 0 ? [new("Nenhuma janela disponível.")] :
                    windows.Select(window => new MenuEntry(window.Title, () => AuxiliaryTaskbarApps.Activate(window), IconChar.WindowRestore)).ToList(), true);
                break;
            case Kind.Clock:
                ShowCalendar(anchor, item.Name);
                break;
            case Kind.Weather:
                var forecast = Forecast(item);
                var dates = forecast?.Days.Take(5).Select(day =>
                    new MenuEntry($"{day.DayName}  {day.TempMin:0}–{day.TempMax:0} °C  ·  {day.PrecipitationProbability}% chuva  ·  {day.ConditionText}",
                        Icon: day.WeatherCode == 0 ? IconChar.Sun : day.WeatherCode >= 51 ? IconChar.CloudRain : IconChar.Cloud)).ToArray();
                ShowMenu(anchor, forecast?.City ?? item.Name,
                    dates is { Length: > 0 } ? dates : [new("Previsão indisponível no momento.")]);
                break;
            case Kind.Battery:
                ShowBatteryMenu(anchor, item.Name);
                break;
            case Kind.System:
                ShowSystemMenu(anchor, item.Name);
                break;
            case Kind.Widget:
                if (Widget(item) is { GraphStyle: HudGraphStyle.MediaPlayer }) ShowMediaMenu(anchor, item.Name);
                else if (Widget(item) is { } widget) ShowWidget(anchor, item.Name, widget);
                else ShowMenu(anchor, item.Name, [new("Widget não encontrado no perfil atual.")]);
                break;
            case Kind.MediaPlayer:
                ShowMediaMenu(anchor, item.Name);
                break;
            case Kind.Sensor:
                await ShowHardware(anchor, item);
                break;
            case Kind.WindowsControl:
                if (WindowsCardActions.Describe(item.Action).Interaction == CardInteraction.Slider)
                {
                    var state = await WindowsCardActions.ReadAsync(item.Action);
                    if (!IsDisposed && !anchor.IsDisposed && request == _menuRequest) ShowSlider(anchor, item, state.Percent);
                }
                else
                {
                    var message = await WindowsCardActions.ExecuteAsync(new DesktopCardConfig { Action = item.Action });
                    if (message != null && !IsDisposed) MessageBox.Show(this, message, item.Name);
                }
                break;
        }
    }

    private static MenuEntry[] Links(IEnumerable<ShortcutBarItem> links, string empty, IconChar fallback)
    {
        var entries = links.Select(link => new MenuEntry(link.Name, () => AuxiliaryTaskbarApps.Open(link), fallback, link)).ToArray();
        return entries.Length == 0 ? [new(empty)] : entries;
    }

    private void ShowBatteryMenu(Control anchor, string title)
    {
        var state = SystemInformation.PowerStatus;
        string source = state.PowerLineStatus switch
        {
            PowerLineStatus.Online => "Conectado à energia",
            PowerLineStatus.Offline => "Usando bateria",
            _ => "Fonte de energia indisponível"
        };
        var entries = new List<MenuEntry> { new(source, Icon: IconChar.Plug) };
        bool hasBattery = (state.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) == 0 &&
            state.BatteryChargeStatus != BatteryChargeStatus.Unknown;
        entries.Add(new MenuEntry(hasBattery ? $"Carga da bateria  ·  {Battery()}" : "Bateria indisponível ou não instalada",
            Icon: hasBattery ? IconChar.BatteryHalf : IconChar.BatteryEmpty));
        if (hasBattery && (state.BatteryChargeStatus & BatteryChargeStatus.Charging) != 0)
            entries.Add(new MenuEntry("Carregando", Icon: IconChar.Bolt));
        if (state.BatteryLifeRemaining >= 0)
            entries.Add(new MenuEntry($"Autonomia estimada: {TimeSpan.FromSeconds(state.BatteryLifeRemaining):h\\:mm}", Icon: IconChar.Clock));
        entries.Add(new MenuEntry("Configurações de energia", () =>
            WindowsCardActions.OpenSettings(WindowsCardActions.Describe(DesktopCardAction.EnergySaver)), IconChar.Cog));
        ShowMenu(anchor, title, entries);
    }

    private void ShowSystemMenu(Control anchor, string title) => ShowMenu(anchor, title,
    [
        new("Configurações do Windows", () => WindowsCardActions.OpenSettings(WindowsCardActions.Describe(DesktopCardAction.Settings)), IconChar.Cog),
        new("Agendar otimização de disco", () => AuxiliaryTaskbarTools.ScheduleDiskOptimization(this), IconChar.Calendar),
        new("Otimizar unidades do Windows", () => AuxiliaryTaskbarTools.OpenTool("dfrgui.exe"), IconChar.Hdd),
        new("Abrir Agendador de Tarefas", () => AuxiliaryTaskbarTools.OpenTool("taskschd.msc"), IconChar.List),
        new("Gerenciador de Tarefas", () => AuxiliaryTaskbarTools.OpenTool("Taskmgr.exe"), IconChar.ChartBar),
        new("Bloquear", () => WindowsCardActions.ExecuteAsync(new DesktopCardConfig { Action = DesktopCardAction.Lock }).GetAwaiter().GetResult(), IconChar.Lock),
        new("Suspender", () => AuxiliaryTaskbarTools.Suspend(this), IconChar.Moon),
        new("Reiniciar", () => AuxiliaryTaskbarTools.Power(this, true), IconChar.Sync),
        new("Desligar", () => AuxiliaryTaskbarTools.Power(this, false), IconChar.PowerOff)
    ]);

    private void ShowMenu(Control anchor, string title, IReadOnlyList<MenuEntry> entries, bool searchable = false)
    {
        int rowHeight = Math.Max(32, Math.Clamp(_config.FontSize, 8, 28) + 20);
        int height = 48 + (searchable ? 36 : 0) + rowHeight * Math.Max(1, entries.Count);
        var panel = MenuPanel(title, height);
        var scroll = PopupScroll(panel);
        var rows = new MenuRows(scroll, panel.BackColor, _ink, _accent, ReadColor(_config.IconColor, _accent), rowHeight,
            entry => { if (entry.Run is { } run) RunFromPopup(title, run); });
        scroll.Content.Controls.Add(rows);
        rows.Dock = DockStyle.Fill;
        var search = new TextBox { Dock = DockStyle.Top, PlaceholderText = "Buscar", BorderStyle = BorderStyle.FixedSingle,
            BackColor = Blend(panel.BackColor, _ink, .10f), ForeColor = _ink, Visible = searchable };
        int minimumHeight = panel.Padding.Vertical + Math.Max(32, panel.Font.Height + 9) + rowHeight +
            (searchable ? search.PreferredHeight : 0);
        panel.Height = Math.Max(panel.Height, minimumHeight);
        panel.Controls.Add(scroll);
        panel.Controls.Add(search);
        search.BringToFront();
        scroll.BringToFront();
        search.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; rows.InvokeSelection(); }
            else if (e.KeyCode == Keys.Down) { rows.Focus(); e.SuppressKeyPress = true; }
        };
        search.TextChanged += (_, _) => rows.SetEntries(entries.Where(entry =>
            entry.Name.Contains(search.Text.Trim(), StringComparison.CurrentCultureIgnoreCase)).ToArray());
        rows.SetEntries(entries);
        ShowPopup(anchor, panel);
        if (searchable && !_popupFromHover && !search.IsDisposed) search.Focus();
    }

    private void RunFromPopup(string title, Action execute)
    {
        var popup = _popup;
        int request = _menuRequest;
        BeginInvoke(() =>
        {
            if (IsDisposed || request != _menuRequest) return;
            try
            {
                if (popup == _popup) popup?.Close();
                execute();
            }
            catch (Exception ex) when (WindowsCardActions.IsWindowsError(ex))
            { if (!IsDisposed) MessageBox.Show(this, ex.Message, title, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        });
    }

    private ThemedScrollPanel PopupScroll(Panel panel)
    {
        var scroll = new ThemedScrollPanel();
        scroll.ApplyPalette(panel.BackColor, Blend(panel.BackColor, _ink, .10f), Blend(panel.BackColor, _accent, .64f));
        void FitWidth() => scroll.Content.Width = Math.Max(1, scroll.ViewportWidth);
        scroll.Resize += (_, _) => FitWidth();
        // The viewport also resizes when its scrollbar appears.
        scroll.Content.Parent!.Resize += (_, _) => FitWidth();
        return scroll;
    }

    private void ShowCalendar(Control anchor, string title)
    {
        var panel = MenuPanel(title, 365);
        var scroll = PopupScroll(panel);
        var calendar = new TaskbarCalendar(panel.BackColor, _ink, _accent) { Dock = DockStyle.Fill };
        scroll.Content.Controls.Add(calendar);
        void ResizeCalendar() => scroll.Content.Height = calendar.ContentHeight;
        calendar.FontChanged += (_, _) => ResizeCalendar();
        var settings = new IconButton
        {
            Dock = DockStyle.Bottom, Height = 33, Text = "Ajustar data e hora", FlatStyle = FlatStyle.Flat,
            ForeColor = _ink, BackColor = panel.BackColor, IconChar = IconChar.Cog, IconColor = _accent, IconSize = 15,
            TextImageRelation = TextImageRelation.ImageBeforeText
        };
        settings.FlatAppearance.BorderColor = Blend(panel.BackColor, _ink, .19f);
        settings.Click += (_, _) => RunFromPopup(title,
            () => WindowsCardActions.OpenSettings(WindowsCardActions.Describe(DesktopCardAction.ClockSettings)));
        panel.Controls.Add(scroll);
        panel.Controls.Add(settings);
        scroll.BringToFront();
        ResizeCalendar();
        ShowPopup(anchor, panel);
    }

    private void ShowSlider(Control anchor, AuxiliaryTaskbarItem item, int? current)
    {
        if (current == null)
        {
            ShowMenu(anchor, item.Name, [new("Abrir configurações", () => WindowsCardActions.OpenSettings(WindowsCardActions.Describe(item.Action)))]);
            return;
        }
        var panel = MenuPanel(item.Name, 117);
        var slider = new TrackBar { Dock = DockStyle.Top, Minimum = 0, Maximum = 100, Value = Math.Clamp(current.Value, 0, 100),
            TickStyle = TickStyle.None, AccessibleName = item.Name };
        slider.ValueChanged += async (_, _) =>
        {
            try { await WindowsCardActions.SetLevelAsync(item.Action, slider.Value); }
            catch (Exception ex) when (WindowsCardActions.IsWindowsError(ex)) { System.Diagnostics.Debug.WriteLine(ex.Message); }
        };
        panel.Controls.Add(slider);
        slider.BringToFront();
        ShowPopup(anchor, panel);
    }

    private void ShowWidget(Control anchor, string title, HudWidgetConfig widget)
    {
        var panel = MenuPanel(title, widget.Height + 72);
        var content = new Panel { Dock = DockStyle.Fill };
        var paint = new DesktopHudWidgetForm(widget, isPreview: true);
        content.Disposed += (_, _) => paint.Dispose();
        panel.Controls.Add(content);
        content.BringToFront();
        content.Paint += (_, e) => paint.RenderPreview(e.Graphics, content.Width, content.Height, false);
        var timer = new System.Windows.Forms.Timer { Interval = 1000 };
        timer.Tick += (_, _) => content.Invalidate();
        content.Disposed += (_, _) => timer.Dispose();
        timer.Start();
        ShowPopup(anchor, panel);
    }

    private void ShowMediaMenu(Control anchor, string title)
    {
        var panel = MenuPanel(title, 135);
        var track = new Label { Dock = DockStyle.Top, Height = 25, AutoEllipsis = true, ForeColor = _ink };
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        var actions = new (MediaCommand Command, IconChar Icon, string Label)[]
        {
            (MediaCommand.Previous, IconChar.StepBackward, "Anterior"),
            (MediaCommand.Play, IconChar.Play, "Reproduzir"),
            (MediaCommand.Pause, IconChar.Pause, "Pausar"),
            (MediaCommand.Stop, IconChar.Stop, "Parar"),
            (MediaCommand.Next, IconChar.StepForward, "Próxima")
        };
        foreach (var (command, icon, label) in actions)
        {
            var button = new IconButton { Size = new Size(30, 27), IconChar = icon, IconSize = 15,
                IconColor = _ink, Cursor = Cursors.Hand, FlatStyle = FlatStyle.Flat, AccessibleName = label };
            button.FlatAppearance.BorderSize = 0;
            button.Click += async (_, _) => await MediaWidgetPlayback.SendAsync(command);
            buttons.Controls.Add(button);
        }
        panel.Controls.Add(buttons);
        panel.Controls.Add(track);
        track.BringToFront();
        buttons.BringToFront();
        var timer = new System.Windows.Forms.Timer { Interval = 300 };
        timer.Tick += (_, _) => Refresh();
        panel.Disposed += (_, _) => timer.Dispose();
        Refresh();
        timer.Start();
        ShowPopup(anchor, panel);

        void Refresh()
        {
            var state = MediaWidgetPlayback.Current;
            track.Text = state == null ? "Aguardando mídia" : $"{state.PlayerName} · {state.Title}";
            for (int i = 0; i < actions.Length; i++) buttons.Controls[i].Enabled = state?.Can(actions[i].Command) == true;
        }
    }

    private Panel MenuPanel(string title, int desiredHeight)
    {
        var panel = new Panel
        {
            BackColor = Blend(BackColor, _ink, .045f), ForeColor = _ink, Padding = new Padding(8),
            Size = new Size(Math.Clamp(_config.MenuWidth, 200, 680), Math.Clamp(desiredHeight, 85, Math.Clamp(_config.MenuHeight, 100, 800)))
        };
        var font = new Font("Segoe UI", Math.Clamp(_config.FontSize, 8, 28));
        panel.Font = font;
        panel.Disposed += (_, _) => font.Dispose();
        panel.Controls.Add(new Label
        {
            Dock = DockStyle.Top, Height = Math.Max(32, font.Height + 9), Text = title,
            TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, ForeColor = _accent, Padding = new Padding(8, 0, 0, 0)
        });
        return panel;
    }

    private void ShowPopup(Control anchor, Panel content)
    {
        _popup?.Close();
        if (IsDisposed || anchor.IsDisposed || !anchor.IsHandleCreated)
        {
            content.Dispose();
            return;
        }
        Rectangle area = Screen.FromControl(anchor).WorkingArea;
        content.Size = new Size(Math.Min(content.Width, area.Width), Math.Min(content.Height, area.Height));
        bool preview = _openingPreview == anchor;
        var dropDown = CreatePopup(content, preview);
        _popup = dropDown;
        _popupAnchor = anchor;
        anchor.Invalidate();
        _popupFromHover = preview;
        _previewLeftAt = null;
        var source = anchor.RectangleToScreen(anchor.ClientRectangle);
        try
        {
            dropDown.Show(PopupLocation(_config.Edge, source, content.Size, area, _config.PopupAlignment));
            if (!dropDown.Visible && _popup == dropDown)
            {
                ClearPopup();
                dropDown.Dispose();
            }
            else BeginMenuTracking();
        }
        catch
        {
            if (_popup == dropDown) ClearPopup();
            _closedPopups.Remove(dropDown);
            dropDown.Dispose();
            throw;
        }
    }

    private void ClearPopup()
    {
        _popup = null;
        _popupAnchor?.Invalidate();
        _popupAnchor = null;
        _popupFromHover = false;
        _previewLeftAt = null;
    }

    private ToolStripDropDown CreatePopup(Panel content, bool preview)
    {
        ToolStripDropDown dropDown = preview ? new PreviewDropDown() : new ToolStripDropDown();
        dropDown.AutoSize = false;
        dropDown.Margin = dropDown.Padding = Padding.Empty;
        dropDown.BackColor = content.BackColor;
        dropDown.Size = content.Size;
        dropDown.Items.Add(new ToolStripControlHost(content)
        {
            AutoSize = false, Size = content.Size, Margin = Padding.Empty, Padding = Padding.Empty
        });
        dropDown.Closed += (_, _) =>
        {
            if (_popup == dropDown) ClearPopup();
            // WinForms still uses the dropdown handle after raising Closed.
            _closedPopups.Add(dropDown);
            if (IsHandleCreated && !Disposing) BeginInvoke(DisposeClosedPopups);
        };
        return dropDown;
    }

    private void DisposeClosedPopups()
    {
        foreach (var popup in _closedPopups.ToArray())
        {
            _closedPopups.Remove(popup);
            popup.Dispose();
        }
    }

    internal static Point PopupLocation(ShortcutBarEdge edge, Rectangle anchor, Size popup, Rectangle area,
        AuxiliaryTaskbarPopupAlignment alignment = AuxiliaryTaskbarPopupAlignment.Start)
    {
        int x = edge switch
        {
            ShortcutBarEdge.Left => anchor.Right + 4,
            ShortcutBarEdge.Right => anchor.Left - popup.Width - 4,
            _ => Align(anchor.Left, anchor.Width, popup.Width)
        };
        int y = edge switch
        {
            ShortcutBarEdge.Top => anchor.Bottom + 4,
            ShortcutBarEdge.Bottom => anchor.Top - popup.Height - 4,
            _ => Align(anchor.Top, anchor.Height, popup.Height)
        };
        return new Point(Math.Clamp(x, area.Left, Math.Max(area.Left, area.Right - popup.Width)),
            Math.Clamp(y, area.Top, Math.Max(area.Top, area.Bottom - popup.Height)));

        int Align(int start, int size, int menu) => alignment switch
        {
            AuxiliaryTaskbarPopupAlignment.End => start + size - menu,
            AuxiliaryTaskbarPopupAlignment.Center => start + (size - menu) / 2,
            _ => start
        };
    }
}
