using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using FontAwesome.Sharp;
using Master.Models;
using NAudio.CoreAudioApi;

namespace Master.Services;

internal enum CardInteraction { Shortcut, Slider, Toggle, Action, WindowsPanel }

internal sealed record CardActionInfo(DesktopCardAction Action, string Group, string Title, IconChar Icon,
    CardInteraction Interaction, string? SettingsPage = null, ushort Key = 0, bool WithControl = false)
{
    public override string ToString() => Title;
}

internal readonly record struct CardState(int? Percent = null, bool? Active = null);

internal static class WindowsCardActions
{
    private const string Audio = "Áudio e mídia", Network = "Rede e conexões", Screen = "Tela e energia";
    private const string Accessibility = "Acessibilidade", SystemGroup = "Sistema", Apps = "Atalhos";
    private const ushort WindowsKey = 0x5B, ControlKey = 0x11, ShiftKey = 0x10;

    internal static IReadOnlyList<CardActionInfo> Catalog { get; } = [
        new(DesktopCardAction.Shortcut, Apps, "Programa, pasta ou site", IconChar.Link, CardInteraction.Shortcut),
        new(DesktopCardAction.Volume, Audio, "Volume", IconChar.VolumeUp, CardInteraction.Slider, "sound"),
        new(DesktopCardAction.Mute, Audio, "Silenciar áudio", IconChar.VolumeMute, CardInteraction.Toggle, "sound"),
        new(DesktopCardAction.MicrophoneMute, Audio, "Silenciar microfone", IconChar.MicrophoneSlash, CardInteraction.Toggle, "sound"),
        new(DesktopCardAction.PlayPause, Audio, "Reproduzir / pausar", IconChar.Play, CardInteraction.Action, Key: 0xB3),
        new(DesktopCardAction.PreviousTrack, Audio, "Faixa anterior", IconChar.StepBackward, CardInteraction.Action, Key: 0xB1),
        new(DesktopCardAction.NextTrack, Audio, "Próxima faixa", IconChar.StepForward, CardInteraction.Action, Key: 0xB0),
        new(DesktopCardAction.SoundMixer, Audio, "Mixer de volume", IconChar.SlidersH, CardInteraction.WindowsPanel, "apps-volume"),
        new(DesktopCardAction.AudioDevices, Audio, "Dispositivos de áudio", IconChar.Headphones, CardInteraction.WindowsPanel, "sound-devices"),
        new(DesktopCardAction.Sound, Audio, "Configurações de som", IconChar.VolumeUp, CardInteraction.WindowsPanel, "sound"),
        new(DesktopCardAction.Wifi, Network, "Wi-Fi", IconChar.Wifi, CardInteraction.Toggle, "network-wifi"),
        new(DesktopCardAction.Bluetooth, Network, "Bluetooth", IconChar.BluetoothB, CardInteraction.Toggle, "bluetooth"),
        new(DesktopCardAction.AirplaneMode, Network, "Modo avião", IconChar.Plane, CardInteraction.WindowsPanel, "network-airplanemode"),
        new(DesktopCardAction.MobileHotspot, Network, "Hotspot móvel", IconChar.BroadcastTower, CardInteraction.WindowsPanel, "network-mobilehotspot"),
        new(DesktopCardAction.Vpn, Network, "VPN", IconChar.ShieldAlt, CardInteraction.WindowsPanel, "network-vpn"),
        new(DesktopCardAction.Network, Network, "Rede e internet", IconChar.NetworkWired, CardInteraction.WindowsPanel, "network-status"),
        new(DesktopCardAction.Brightness, Screen, "Brilho", IconChar.Sun, CardInteraction.Slider, "display"),
        new(DesktopCardAction.Display, Screen, "Configurações de vídeo", IconChar.Desktop, CardInteraction.WindowsPanel, "display"),
        new(DesktopCardAction.Project, Screen, "Projetar em outra tela", IconChar.Clone, CardInteraction.WindowsPanel, Key: 0x50),
        new(DesktopCardAction.Cast, Screen, "Transmitir sem fio", IconChar.Tv, CardInteraction.WindowsPanel, Key: 0x4B),
        new(DesktopCardAction.NightLight, Screen, "Luz noturna", IconChar.Moon, CardInteraction.WindowsPanel, "nightlight"),
        new(DesktopCardAction.EnergySaver, Screen, "Economia de energia", IconChar.Leaf, CardInteraction.WindowsPanel, "powersleep"),
        new(DesktopCardAction.BalancedPower, Screen, "Plano equilibrado", IconChar.BalanceScale, CardInteraction.Toggle, "powersleep"),
        new(DesktopCardAction.PerformancePower, Screen, "Plano alto desempenho", IconChar.Bolt, CardInteraction.Toggle, "powersleep"),
        new(DesktopCardAction.Battery, Screen, "Uso da bateria", IconChar.BatteryHalf, CardInteraction.WindowsPanel, "batterysaver-usagedetails"),
        new(DesktopCardAction.Accessibility, Accessibility, "Acessibilidade", IconChar.UniversalAccess, CardInteraction.WindowsPanel, Key: 0x55),
        new(DesktopCardAction.LiveCaptions, Accessibility, "Legendas ao vivo", IconChar.ClosedCaptioning, CardInteraction.WindowsPanel, "easeofaccess-closedcaptioning", 0x4C, true),
        new(DesktopCardAction.CaptionSettings, Accessibility, "Estilo das legendas", IconChar.ClosedCaptioning, CardInteraction.WindowsPanel, "easeofaccess-closedcaptioning"),
        new(DesktopCardAction.Magnifier, Accessibility, "Lupa", IconChar.SearchPlus, CardInteraction.WindowsPanel, "easeofaccess-magnifier", 0xBB),
        new(DesktopCardAction.Narrator, Accessibility, "Narrador", IconChar.Comment, CardInteraction.WindowsPanel, "easeofaccess-narrator", 0x0D, true),
        new(DesktopCardAction.OnScreenKeyboard, Accessibility, "Teclado virtual", IconChar.Keyboard, CardInteraction.WindowsPanel, "easeofaccess-keyboard", 0x4F, true),
        new(DesktopCardAction.ColorFilters, Accessibility, "Filtros de cor", IconChar.Adjust, CardInteraction.WindowsPanel, "easeofaccess-colorfilter"),
        new(DesktopCardAction.QuickSettings, SystemGroup, "Configurações rápidas", IconChar.SlidersH, CardInteraction.WindowsPanel, Key: 0x41),
        new(DesktopCardAction.Focus, SystemGroup, "Foco", IconChar.Bullseye, CardInteraction.WindowsPanel, "quiethours"),
        new(DesktopCardAction.Notifications, SystemGroup, "Notificações", IconChar.Bell, CardInteraction.WindowsPanel, "notifications"),
        new(DesktopCardAction.Clipboard, SystemGroup, "Histórico da área de transferência", IconChar.Clipboard, CardInteraction.WindowsPanel, Key: 0x56),
        new(DesktopCardAction.Screenshot, SystemGroup, "Recorte de tela", IconChar.Cut, CardInteraction.WindowsPanel, Key: 0x53),
        new(DesktopCardAction.TaskManager, SystemGroup, "Gerenciador de Tarefas", IconChar.ChartBar, CardInteraction.Action),
        new(DesktopCardAction.Lock, SystemGroup, "Bloquear computador", IconChar.Lock, CardInteraction.Action),
        new(DesktopCardAction.Settings, SystemGroup, "Configurações do Windows", IconChar.Cog, CardInteraction.WindowsPanel, ""),
        new(DesktopCardAction.InstalledApps, SystemGroup, "Aplicativos instalados", IconChar.ThLarge, CardInteraction.WindowsPanel, "appsfeatures"),
        new(DesktopCardAction.Storage, SystemGroup, "Armazenamento", IconChar.Hdd, CardInteraction.WindowsPanel, "storagesense"),
        new(DesktopCardAction.WindowsUpdate, SystemGroup, "Windows Update", IconChar.Sync, CardInteraction.WindowsPanel, "windowsupdate"),
        new(DesktopCardAction.Devices, SystemGroup, "Dispositivos e impressoras", IconChar.Print, CardInteraction.WindowsPanel, "printers"),
        new(DesktopCardAction.MicrophonePrivacy, SystemGroup, "Privacidade do microfone", IconChar.Microphone, CardInteraction.WindowsPanel, "privacy-microphone"),
        new(DesktopCardAction.CameraPrivacy, SystemGroup, "Privacidade da câmera", IconChar.Camera, CardInteraction.WindowsPanel, "privacy-webcam"),
        new(DesktopCardAction.DefaultApps, SystemGroup, "Aplicativos padrão", IconChar.Star, CardInteraction.WindowsPanel, "defaultapps"),
        new(DesktopCardAction.Personalization, SystemGroup, "Personalização", IconChar.PaintBrush, CardInteraction.WindowsPanel, "personalization"),
        new(DesktopCardAction.ClockSettings, SystemGroup, "Data e hora", IconChar.Clock, CardInteraction.WindowsPanel, "dateandtime")
    ];

    private static readonly Dictionary<DesktopCardAction, CardActionInfo> Actions = Catalog.ToDictionary(info => info.Action);
    private static readonly Guid Balanced = new("381b4222-f694-41f0-9685-ff5bb260df2e");
    private static readonly Guid Performance = new("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");
    internal static CardActionInfo Describe(DesktopCardAction action) => Actions.GetValueOrDefault(action, Catalog[0]);
    internal static bool ReadsState(DesktopCardAction action) => Describe(action).Interaction is CardInteraction.Toggle or CardInteraction.Slider;

    internal static async Task<CardState> ReadAsync(DesktopCardAction action)
    {
        try
        {
            return action switch
            {
                DesktopCardAction.Wifi or DesktopCardAction.Bluetooth => new(Active: await WindowsCardRadios.ReadAsync(RadioKind(action))),
                DesktopCardAction.Volume => await Task.Run(() => WithAudio(DataFlow.Render, endpoint =>
                    new CardState((int)Math.Round(endpoint.MasterVolumeLevelScalar * 100), !endpoint.Mute))),
                DesktopCardAction.Mute or DesktopCardAction.MicrophoneMute => await Task.Run(() =>
                    WithAudio(action == DesktopCardAction.Mute ? DataFlow.Render : DataFlow.Capture,
                        endpoint => new CardState(Active: endpoint.Mute))),
                DesktopCardAction.Brightness => new(Percent: await Task.Run(ReadBrightness)),
                DesktopCardAction.BalancedPower or DesktopCardAction.PerformancePower =>
                    new(Active: await Task.Run(() => IsPowerPlanActive(PowerPlan(action)))),
                _ => default
            };
        }
        catch (Exception ex) when (IsWindowsError(ex)) { return default; }
    }

    internal static async Task<string?> ExecuteAsync(DesktopCardConfig card)
    {
        var action = card.Action;
        var info = Describe(action);
        switch (action)
        {
            case DesktopCardAction.Shortcut:
                if (WindowsInstalledApps.IsTarget(card.Shortcut.Target)) WindowsInstalledApps.Open(card.Shortcut.Target);
                else ShortcutTargets.Open(card.Shortcut.Target);
                return null;
            case DesktopCardAction.Mute:
            case DesktopCardAction.MicrophoneMute:
                await Task.Run(() => WithAudio(action == DesktopCardAction.MicrophoneMute ? DataFlow.Capture : DataFlow.Render,
                    endpoint => endpoint.Mute = !endpoint.Mute));
                return null;
            case DesktopCardAction.Wifi:
            case DesktopCardAction.Bluetooth:
                try
                {
                    if (await WindowsCardRadios.ToggleAsync(RadioKind(action))) return null;
                }
                catch (Exception ex) when (IsWindowsError(ex)) { }
                OpenSettings(info);
                return "Controle direto indisponível";
            case DesktopCardAction.BalancedPower:
            case DesktopCardAction.PerformancePower:
                var plan = PowerPlan(action);
                if (await Task.Run(() => PowerSetActiveScheme(0, in plan)) == 0) return null;
                OpenSettings(info);
                return "Plano indisponível";
            case DesktopCardAction.TaskManager:
                Start(Path.Combine(Environment.SystemDirectory, "Taskmgr.exe"));
                return null;
            case DesktopCardAction.Lock:
                if (!LockWorkStation()) throw new Win32Exception();
                return null;
        }

        if (info.Key != 0 && (action != DesktopCardAction.LiveCaptions || OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621)))
        {
            if (info.Interaction == CardInteraction.Action) SendKeys([info.Key]);
            else if (action == DesktopCardAction.Screenshot) SendKeys([WindowsKey, ShiftKey, info.Key]);
            else if (info.WithControl) SendKeys([WindowsKey, ControlKey, info.Key]);
            else SendKeys([WindowsKey, info.Key]);
        }
        else OpenSettings(info);
        return null;
    }

    internal static Task<bool> SetLevelAsync(DesktopCardAction action, int percent) => Task.Run(() =>
    {
        percent = Math.Clamp(percent, 0, 100);
        return action == DesktopCardAction.Volume
            ? WithAudio(DataFlow.Render, endpoint => { endpoint.MasterVolumeLevelScalar = percent / 100f; return true; })
            : SetBrightness(percent);
    });

    internal static void OpenSettings(CardActionInfo info)
    {
        if (info.SettingsPage is string page) Start("ms-settings:" + page);
    }

    internal static bool IsWindowsError(Exception error) => error is COMException or Win32Exception or
        IOException or InvalidOperationException or UnauthorizedAccessException or ManagementException or
        TimeoutException or OperationCanceledException or NotSupportedException or ArgumentException;

    private static T WithAudio<T>(DataFlow direction, Func<AudioEndpointVolume, T> use)
    {
        using var devices = new MMDeviceEnumerator();
        using var device = devices.GetDefaultAudioEndpoint(direction, Role.Multimedia);
        return use(device.AudioEndpointVolume);
    }

    private static int? ReadBrightness()
    {
        using var searcher = new ManagementObjectSearcher(@"root\WMI", "SELECT Active, CurrentBrightness FROM WmiMonitorBrightness WHERE Active = TRUE");
        using var monitors = searcher.Get();
        foreach (ManagementObject monitor in monitors)
        {
            using (monitor) return Convert.ToInt32(monitor["CurrentBrightness"]);
        }
        return null;
    }

    private static bool SetBrightness(int percent)
    {
        using var searcher = new ManagementObjectSearcher(@"root\WMI", "SELECT * FROM WmiMonitorBrightnessMethods WHERE Active = TRUE");
        using var monitors = searcher.Get();
        bool changed = false;
        foreach (ManagementObject monitor in monitors)
        {
            using (monitor)
            using (var input = monitor.GetMethodParameters("WmiSetBrightness"))
            {
                input["Timeout"] = 0u;
                input["Brightness"] = (byte)percent;
                using var result = monitor.InvokeMethod("WmiSetBrightness", input, null);
                changed |= result != null && Convert.ToUInt32(result["ReturnValue"]) == 0;
            }
        }
        return changed;
    }

    private static Guid PowerPlan(DesktopCardAction action) => action == DesktopCardAction.BalancedPower ? Balanced : Performance;

    private static bool? IsPowerPlanActive(Guid plan)
    {
        if (PowerGetActiveScheme(0, out nint active) != 0 || active == 0) return null;
        try { return Marshal.PtrToStructure<Guid>(active) == plan; }
        finally { LocalFree(active); }
    }

    private static WindowsCardRadios.Kind RadioKind(DesktopCardAction action) =>
        action == DesktopCardAction.Wifi ? WindowsCardRadios.Kind.Wifi : WindowsCardRadios.Kind.Bluetooth;

    private static void Start(string target)
    {
        using var process = Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
    }

    internal static void OpenStartMenu() => SendKeys([WindowsKey]);

    private static void SendKeys(ushort[] keys)
    {
        var input = new Input[keys.Length * 2];
        for (int i = 0; i < keys.Length; i++)
        {
            input[i] = KeyInput(keys[i], false);
            input[^(i + 1)] = KeyInput(keys[i], true);
        }
        if (SendInput((uint)input.Length, input, Marshal.SizeOf<Input>()) != input.Length)
            throw new Win32Exception();

        static Input KeyInput(ushort key, bool release) => new()
        {
            Type = 1,
            Data = new InputData { Key = new KeyboardInput { VirtualKey = key, Flags = release ? 2u : 0u } }
        };
    }

    [StructLayout(LayoutKind.Sequential)] private struct Input { public uint Type; public InputData Data; }
    [StructLayout(LayoutKind.Explicit)] private struct InputData
    {
        [FieldOffset(0)] public KeyboardInput Key;
        [FieldOffset(0)] public MouseInput Mouse;
    }
    [StructLayout(LayoutKind.Sequential)] private struct KeyboardInput
    {
        public ushort VirtualKey, ScanCode;
        public uint Flags, Time;
        public nuint ExtraInfo;
    }
    [StructLayout(LayoutKind.Sequential)] private struct MouseInput
    {
        public int X, Y;
        public uint MouseData, Flags, Time;
        public nuint ExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)] private static extern uint SendInput(uint count, Input[] inputs, int size);
    [DllImport("user32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool LockWorkStation();
    [DllImport("powrprof.dll")] private static extern uint PowerGetActiveScheme(nint root, out nint plan);
    [DllImport("powrprof.dll")] private static extern uint PowerSetActiveScheme(nint root, in Guid plan);
    [DllImport("kernel32.dll")] private static extern nint LocalFree(nint memory);
}
