using System.IO;
using FontAwesome.Sharp;
using Master.Models;
using Kind = Master.Models.AuxiliaryTaskbarItemKind;

namespace Master.Services;

internal static class AuxiliaryTaskbarCatalog
{
    internal static string Label(Kind kind) => kind switch
    {
        Kind.Start => "Iniciar",
        Kind.Favorites => "Favoritos",
        Kind.Recent => "Recentes",
        Kind.Games => "Jogos",
        Kind.InstalledApps => "Aplicativos",
        Kind.Windows => "Janelas abertas",
        Kind.Shortcut => "Atalho",
        Kind.Sensor => "Sensor do computador",
        Kind.Clock => "Relógio",
        Kind.Weather => "Clima",
        Kind.System => "Sistema",
        Kind.Battery => "Bateria",
        Kind.Menu => "Menu personalizado",
        Kind.Widget => "Widget da área de trabalho",
        Kind.WindowsControl => "Controle do Windows",
        Kind.MediaPlayer => "Media Player",
        Kind.AudioWave => "Barra Wave",
        _ => "Item"
    };

    internal static IconChar Icon(Kind kind) => kind switch
    {
        Kind.Favorites => IconChar.Star,
        Kind.Recent => IconChar.History,
        Kind.Games => IconChar.Gamepad,
        Kind.InstalledApps => IconChar.ThLarge,
        Kind.Windows => IconChar.WindowRestore,
        Kind.Sensor => IconChar.Microchip,
        Kind.Clock => IconChar.Clock,
        Kind.Weather => IconChar.CloudSun,
        Kind.System => IconChar.PowerOff,
        Kind.Battery => IconChar.BatteryHalf,
        Kind.Menu => IconChar.List,
        Kind.Widget => IconChar.ChartBar,
        Kind.MediaPlayer => IconChar.Music,
        Kind.AudioWave => IconChar.WaveSquare,
        _ => IconChar.Link
    };

    internal static bool UsesLinks(Kind kind) => kind is Kind.Favorites or Kind.Games or Kind.Menu;

    internal static HudWidgetConfig? Widget(AuxiliaryTaskbarItem item) =>
        item.Kind == Kind.Widget ? JsonConfigService.Settings.HudWidgets.FirstOrDefault(widget => widget.Id == item.Value) : null;

    internal static IconChar DefaultIcon(AuxiliaryTaskbarItem item) => item.Kind switch
    {
        Kind.WindowsControl => WindowsCardActions.Describe(item.Action).Icon,
        Kind.Widget when Widget(item)?.GraphStyle == HudGraphStyle.MediaPlayer => IconChar.Music,
        Kind.Widget when Widget(item)?.GraphStyle == HudGraphStyle.AudioWave => IconChar.WaveSquare,
        Kind.Sensor when TaskbarHardwareDetails.GroupFor(item.Value) == TaskbarHardwareGroup.Fans => IconChar.Fan,
        Kind.Sensor when item.Value.StartsWith("gpu_", StringComparison.Ordinal) => IconChar.Desktop,
        Kind.Sensor when item.Value.StartsWith("ram_", StringComparison.Ordinal) => IconChar.Memory,
        Kind.Sensor when item.Value.StartsWith("disk_", StringComparison.Ordinal) => IconChar.Hdd,
        Kind.Sensor when item.Value.StartsWith("net_wifi_", StringComparison.Ordinal) => IconChar.Wifi,
        Kind.Sensor when item.Value.StartsWith("net_", StringComparison.Ordinal) => IconChar.NetworkWired,
        _ => Icon(item.Kind)
    };

    internal static AuxiliaryTaskbarDisplay DefaultDisplay(AuxiliaryTaskbarItem item) => item.Kind switch
    {
        Kind.MediaPlayer => AuxiliaryTaskbarDisplay.MediaControls,
        Kind.AudioWave => AuxiliaryTaskbarDisplay.AudioWave,
        Kind.Widget => Widget(item)?.GraphStyle switch
        {
            HudGraphStyle.MediaPlayer => AuxiliaryTaskbarDisplay.MediaControls,
            HudGraphStyle.AudioWave => AuxiliaryTaskbarDisplay.AudioWave,
            _ => AuxiliaryTaskbarDisplay.Value
        },
        _ => AuxiliaryTaskbarDisplay.Default
    };

    internal static AuxiliaryTaskbarDisplay Display(AuxiliaryTaskbarItem item) =>
        item.Display == AuxiliaryTaskbarDisplay.Default ? DefaultDisplay(item) : item.Display;

    internal static AuxiliaryTaskbarConfig CreatePreset(int index)
    {
        var favorites = Item(Kind.Favorites);
        var system = Environment.SystemDirectory;
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        AddFavorite("Explorador de Arquivos", Path.Combine(windows, "explorer.exe"));
        AddFavorite("Bloco de Notas", Path.Combine(system, "notepad.exe"));
        AddFavorite("Calculadora", Path.Combine(system, "calc.exe"));

        return index switch
        {
            1 => new AuxiliaryTaskbarConfig
            {
                Name = "Monitor de desempenho", Edge = ShortcutBarEdge.Right, LengthPercent = 72, Thickness = 138,
                Items = [Item(Kind.Start), Sensor("CPU", "cpu_total"), Sensor("GPU", "gpu_usage"),
                    Sensor("RAM", "ram_usage_percent"), Sensor("Fan CPU", "cpu_fan"), Sensor("Fan GPU", "gpu_fan"),
                    Item(Kind.Weather), Item(Kind.Clock), Item(Kind.System)]
            },
            2 => new AuxiliaryTaskbarConfig
            {
                Name = "Barra de jogos", Edge = ShortcutBarEdge.Bottom, LengthPercent = 85,
                Items = [Item(Kind.Start), Item(Kind.Games), Item(Kind.Windows), favorites,
                    Sensor("CPU", "cpu_total"), Sensor("GPU", "gpu_usage"), Item(Kind.Clock), Item(Kind.System)]
            },
            3 => new AuxiliaryTaskbarConfig { Items = [Item(Kind.Start)] },
            _ => new AuxiliaryTaskbarConfig
            {
                Items = [Item(Kind.Start), favorites, Item(Kind.Recent), Item(Kind.InstalledApps), Item(Kind.Games),
                    Item(Kind.Windows), Sensor("CPU", "cpu_total"), Sensor("GPU", "gpu_usage"), Sensor("Fan", "cpu_fan"),
                    Item(Kind.Weather), Item(Kind.Battery), Item(Kind.Clock), Item(Kind.System)]
            }
        };

        void AddFavorite(string name, string file)
        {
            if (File.Exists(file)) favorites.Links.Add(new ShortcutBarItem { Name = name, Target = file });
        }
    }

    internal static AuxiliaryTaskbarItem Item(Kind kind) => new() { Kind = kind, Name = Label(kind) };
    private static AuxiliaryTaskbarItem Sensor(string label, string id) => new() { Kind = Kind.Sensor, Name = label, Value = id };
}
