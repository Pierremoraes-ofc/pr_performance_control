using Master.Controls;
using Master.Services;

namespace Master;

public partial class MasterForm
{
    private readonly ToolStripMenuItem _trayGame = new("Monitorar FPS");
    private readonly ToolStripMenuItem _trayProfiles = new("Perfil ativo");

    private void SetupTrayActions()
    {
        _trayGame.DropDownItems.Add(new ToolStripMenuItem("Abrir Monitor de Jogo", null, (_, _) => OpenTrayGameMonitor()));
        _trayGame.DropDownOpening += (_, _) => PopulateTrayGames();
    }

    private void RefreshTrayActions()
    {
        _trayGame.Text = biblioteca._formSystem?.MonitoredGame == null ? "  Monitorar FPS" : "  Monitorar FPS [Ativo]";
        foreach (var item in _trayProfiles.DropDownItems.Cast<ToolStripItem>().ToArray()) item.Dispose();
        foreach (var profile in ProfileManagerService.Profiles)
        {
            var entry = new ToolStripMenuItem(profile.Name.Replace("&", "&&")) { Checked = profile.Id == ProfileManagerService.ActiveProfileId };
            entry.Click += (_, _) =>
            {
                if (profile.Id == ProfileManagerService.ActiveProfileId || !ProfileManagerService.ApplyProfile(profile.Id)) return;
                biblioteca.Notification("success", "Perfil carregado", $"O perfil '{profile.Name}' está ativo.");
            };
            _trayProfiles.DropDownItems.Add(entry);
        }
        _trayProfiles.Enabled = _trayProfiles.DropDownItems.Count > 0;
    }

    private void PopulateTrayGames()
    {
        foreach (var item in _trayGame.DropDownItems.Cast<ToolStripItem>().Skip(1).ToArray()) item.Dispose();
        _trayGame.DropDownItems.Add(new ToolStripSeparator());
        var system = biblioteca._formSystem;
        if (system?.MonitoredGame is { } active)
        {
            _trayGame.DropDownItems.Add(new ToolStripMenuItem(LimitTitle(active.WindowTitle)) { Checked = true, Enabled = false });
            _trayGame.DropDownItems.Add(new ToolStripMenuItem("Desativar monitoramento", null, (_, _) => system.StopGameMonitoring()));
        }
        else if (system != null)
        {
            var games = GameTarget.ListWindows();
            if (games.Length == 0) _trayGame.DropDownItems.Add(new ToolStripMenuItem("Nenhuma janela disponível") { Enabled = false });
            foreach (var target in games)
            {
                var item = new ToolStripMenuItem($"{LimitTitle(target.WindowTitle)} ({target.ProcessName})");
                item.Click += (_, _) =>
                {
                    if (system.StartGameMonitoring(target) is string error)
                        biblioteca.Notification("error", GameMonitorControl.PageTitle, error);
                };
                _trayGame.DropDownItems.Add(item);
            }
        }
        DarkMenuRenderer.ApplyThemeToItems(_trayGame.DropDownItems, biblioteca.DayNight == 1);
    }

    private void OpenTrayGameMonitor()
    {
        RestaurarForm();
        biblioteca._formSystem?.MenuSelect(SistemaMenu.GameMonitor, GameMonitorControl.PageTitle);
    }

    private static string LimitTitle(string title) => (title.Length > 62 ? title[..59] + "…" : title).Replace("&", "&&");
}
