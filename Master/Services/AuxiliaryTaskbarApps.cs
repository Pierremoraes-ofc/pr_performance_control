using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Master.Models;
using Microsoft.Win32;

namespace Master.Services;

internal sealed record TaskbarWindow(nint Handle, uint ProcessId, string Title);

internal static class AuxiliaryTaskbarApps
{
    private const string SteamGamePrefix = "steam://rungameid/";
    private const string EpicGamePrefix = "com.epicgames.launcher://apps/";
    private const string EpicGameQuery = "?action=launch&silent=true";
    private static readonly string HistoryPath = Path.Combine(AppPaths.Preferences, "taskbar-recent.json");
    private static readonly Regex SteamField = new("\\s*\"(?<key>[^\"]+)\"\\s+\"(?<value>(?:\\\\.|[^\"\\\\])*)\"", RegexOptions.CultureInvariant);
    private static List<ShortcutBarItem>? _recent;
    private static nint _lastWindow;
    private static Task<List<ShortcutBarItem>>? _gameScan;
    private static long _gameScanExpires;

    private static List<ShortcutBarItem> History => _recent ??= LoadRecent();
    internal static IReadOnlyList<ShortcutBarItem> Recent => History;

    internal static bool IsLaunchable(string target) =>
        ShortcutTargets.IsValid(target) || WindowsInstalledApps.IsTarget(target) || IsSteamGame(target) || IsEpicGame(target);

    internal static bool IsSteamGame(string target) => target.StartsWith(SteamGamePrefix, StringComparison.OrdinalIgnoreCase) &&
        uint.TryParse(target.AsSpan(SteamGamePrefix.Length), System.Globalization.NumberStyles.None,
            System.Globalization.CultureInfo.InvariantCulture, out uint id) && id > 0;

    private static bool IsEpicGame(string target) =>
        target.StartsWith(EpicGamePrefix, StringComparison.OrdinalIgnoreCase) && target.EndsWith(EpicGameQuery, StringComparison.Ordinal) &&
        target[EpicGamePrefix.Length..^EpicGameQuery.Length].Split("%3A", StringSplitOptions.None) is { Length: 1 or 3 } fields &&
        fields.All(IsEpicId);

    private static bool IsEpicId(string? value) => value is { Length: > 0 and <= 128 } &&
        value.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_' or '.');

    internal static void Open(ShortcutBarItem app)
    {
        if (WindowsInstalledApps.IsTarget(app.Target)) WindowsInstalledApps.Open(app.Target);
        else if (IsSteamGame(app.Target) || IsEpicGame(app.Target))
        {
            using var process = Process.Start(new ProcessStartInfo(app.Target) { UseShellExecute = true });
        }
        else ShortcutTargets.Open(app.Target);
        if (WindowsInstalledApps.IsTarget(app.Target) || IsSteamGame(app.Target) || IsEpicGame(app.Target) ||
            Path.GetExtension(app.Target).Equals(".exe", StringComparison.OrdinalIgnoreCase))
            Remember(app);
    }

    internal static void ObserveForeground()
    {
        nint window = GetForegroundWindow();
        if (window == _lastWindow) return;
        _lastWindow = window;
        if (ReadWindow(window) is not { } entry) return;

        try
        {
            using var process = Process.GetProcessById((int)entry.ProcessId);
            if (process.ProcessName is "explorer" or "SearchHost" or "StartMenuExperienceHost" or "ShellExperienceHost") return;
            string? appId = ReadApplicationId(process);
            if (appId != null)
            {
                // A packaged window title can contain a document or web page. Store only the app identity.
                string? name = process.MainModule?.FileVersionInfo.FileDescription;
                Remember(new ShortcutBarItem { Target = appId, Name = string.IsNullOrWhiteSpace(name) ? process.ProcessName : name });
                return;
            }
            if (process.ProcessName == "ApplicationFrameHost") return;
            var module = process.MainModule;
            if (module == null || !File.Exists(module.FileName)) return;
            var description = module.FileVersionInfo.FileDescription;
            Remember(new ShortcutBarItem
            {
                Target = module.FileName,
                Name = string.IsNullOrWhiteSpace(description) ? process.ProcessName : description
            });
        }
        catch (Exception ex) when (WindowsCardActions.IsWindowsError(ex)) { }
    }

    private static string? ReadApplicationId(Process process)
    {
        if (process.ProcessName == "ApplicationFrameHost") return null;
        var id = new StringBuilder(201);
        uint length = (uint)id.Capacity;
        try
        {
            if (GetApplicationUserModelId(process.Handle, ref length, id) != 0) return null;
            string target = WindowsInstalledApps.Prefix + id;
            return WindowsInstalledApps.IsTarget(target) ? target : null;
        }
        catch (Win32Exception) { return null; }
    }

    internal static void ClearRecent()
    {
        _recent = [];
        _lastWindow = GetForegroundWindow();
        SaveRecent();
    }

    private static void Remember(ShortcutBarItem app)
    {
        var recent = History;
        if (recent.Count > 0 && recent[0].Target.Equals(app.Target, StringComparison.OrdinalIgnoreCase)) return;
        recent.RemoveAll(item => item.Target.Equals(app.Target, StringComparison.OrdinalIgnoreCase));
        recent.Insert(0, new ShortcutBarItem { Name = app.Name, Target = app.Target, IconSourcePath = app.IconSourcePath, IconPng = app.IconPng });
        if (recent.Count > 30) recent.RemoveAt(recent.Count - 1);
        SaveRecent();
    }

    private static List<ShortcutBarItem> LoadRecent()
    {
        try
        {
            if (File.Exists(HistoryPath))
                return JsonSerializer.Deserialize<List<ShortcutBarItem>>(File.ReadAllText(HistoryPath)) ?? [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { }
        return [];
    }

    private static void SaveRecent()
    {
        try
        {
            AppPaths.EnsureDirectories();
            string temporary = HistoryPath + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(_recent));
            File.Move(temporary, HistoryPath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Debug.WriteLine(ex.Message); }
    }

    internal static List<TaskbarWindow> ListWindows()
    {
        var windows = new List<TaskbarWindow>();
        EnumWindows((window, _) =>
        {
            if (ReadWindow(window) is { } entry) windows.Add(entry);
            return true;
        }, 0);
        return windows;
    }

    private static TaskbarWindow? ReadWindow(nint window)
    {
        if (window == 0 || window == GetShellWindow() || !IsWindowVisible(window) || GetWindow(window, 4) != 0 ||
            (GetWindowLong(window, -20) & 0x80) != 0 ||
            DwmGetWindowAttribute(window, 14, out int cloaked, sizeof(int)) == 0 && cloaked != 0) return null;
        GetWindowThreadProcessId(window, out uint pid);
        if (pid == 0 || pid == Environment.ProcessId) return null;
        var title = new StringBuilder(512);
        return GetWindowText(window, title, title.Capacity) > 0 ? new TaskbarWindow(window, pid, title.ToString()) : null;
    }

    internal static void Activate(TaskbarWindow window)
    {
        if (GetWindowThreadProcessId(window.Handle, out uint pid) == 0 || pid != window.ProcessId) return;
        if (IsIconic(window.Handle)) ShowWindowAsync(window.Handle, 9);
        SetForegroundWindow(window.Handle);
    }

    internal static List<ShortcutBarItem> DiscoverGames()
    {
        var games = new List<ShortcutBarItem>();
        DiscoverSteamGames(games);
        DiscoverEpicGames(games);
        return games.DistinctBy(item => item.Target, StringComparer.OrdinalIgnoreCase)
            .OrderBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    internal static Task<List<ShortcutBarItem>> DiscoverGamesAsync()
    {
        long now = Environment.TickCount64;
        if (_gameScan == null || _gameScan.IsCompleted && now >= _gameScanExpires)
        {
            _gameScan = Task.Run(DiscoverGames);
            _gameScanExpires = now + 120_000;
        }
        return _gameScan;
    }

    private static void DiscoverSteamGames(List<ShortcutBarItem> games)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            string root = key?.GetValue("SteamPath") as string ??
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam");
            if (!Directory.Exists(root)) return;
            var libraries = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { root };
            string libraryFile = Path.Combine(root, "steamapps", "libraryfolders.vdf");
            if (File.Exists(libraryFile))
            {
                foreach (var (field, value) in ReadSteamFields(libraryFile))
                    if (field.Equals("path", StringComparison.OrdinalIgnoreCase) && Path.IsPathFullyQualified(value))
                        libraries.Add(value);
            }
            foreach (string library in libraries)
            {
                string steamApps = Path.Combine(library, "steamapps");
                if (!Directory.Exists(steamApps)) continue;
                foreach (string manifest in Directory.EnumerateFiles(steamApps, "appmanifest_*.acf"))
                    TryAddSteamGame(games, steamApps, manifest);
            }
        }
        catch (Exception ex) when (WindowsCardActions.IsWindowsError(ex) || ex is System.Security.SecurityException) { Debug.WriteLine(ex.Message); }
    }

    private static void TryAddSteamGame(List<ShortcutBarItem> games, string steamApps, string manifest)
    {
        try
        {
            var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (key, value) in ReadSteamFields(manifest)) fields.TryAdd(key, value);
            if (!fields.TryGetValue("appid", out string? id) || !IsSteamGame(SteamGamePrefix + id) ||
                !fields.TryGetValue("name", out string? name) || string.IsNullOrWhiteSpace(name) ||
                !fields.TryGetValue("installdir", out string? install) || string.IsNullOrWhiteSpace(install) ||
                install.IndexOfAny(['\\', '/', ':']) >= 0 ||
                install is "." or ".." || !Directory.Exists(Path.Combine(steamApps, "common", install)) ||
                name.StartsWith("Steamworks Common Redistributables", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("Proton ", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("Steam Linux Runtime", StringComparison.OrdinalIgnoreCase)) return;
            games.Add(new ShortcutBarItem
            {
                Name = name, Target = SteamGamePrefix + id,
                IconSourcePath = TryFindSteamIcon(Path.Combine(steamApps, "common", install), name)
            });
        }
        catch (Exception ex) when (WindowsCardActions.IsWindowsError(ex)) { Debug.WriteLine(ex.Message); }
    }

    private static string? TryFindSteamIcon(string folder, string name)
    {
        try { return FindSteamExecutable(folder, name); }
        catch (Exception ex) when (WindowsCardActions.IsWindowsError(ex) || ex is ExternalException)
        {
            Debug.WriteLine(ex.Message);
            return null;
        }
    }

    internal static string? FindSteamExecutable(string folder, string gameName)
    {
        string title = Normalize(gameName), install = Normalize(Path.GetFileName(folder));
        var directories = new Queue<(string Folder, int Depth)>();
        directories.Enqueue((folder, 0));
        int visited = 0;
        var candidates = new List<(string Path, int Score)>();
        while (directories.Count > 0 && visited++ < 420)
        {
            var (directory, depth) = directories.Dequeue();
            var options = new EnumerationOptions
            {
                IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.System,
                MatchCasing = MatchCasing.CaseInsensitive
            };
            foreach (string file in Directory.EnumerateFiles(directory, "*.exe", options).Take(80))
            {
                string name = Normalize(Path.GetFileNameWithoutExtension(file));
                if (name.Length < 2 || name.StartsWith("vc", StringComparison.Ordinal) &&
                    name.Contains("redist", StringComparison.Ordinal) ||
                    new[] { "uninstall", "crash", "setup", "benchmark", "easyanticheat", "battlEye", "prereq", "helper", "reporter",
                        "updater", "steamerror", "cef", "webview", "unitycrash", "dxsetup", "installer" }
                    .Any(part => name.Contains(part, StringComparison.OrdinalIgnoreCase))) continue;
                int score = 40 - depth * 4;
                if (name == title || name == install) score += 180;
                else if (name.Length >= 4 && (title.Contains(name) || install.Contains(name))) score += 100;
                else if (title.Length >= 4 && name.StartsWith(title, StringComparison.Ordinal) ||
                    install.Length >= 4 && name.StartsWith(install, StringComparison.Ordinal)) score += 95;
                if (name.Contains("shipping")) score += 35;
                if (name.Contains("launcher")) score -= 32;
                if (name.Contains("server")) score -= 45;
                candidates.Add((file, score));
            }
            if (depth >= 6) continue;
            foreach (string child in Directory.EnumerateDirectories(directory, "*", options).Take(120))
            {
                string name = Normalize(Path.GetFileName(child));
                if (name.Contains("redist") || name is "engine" or "content" or "plugins" or "docs" or "support" or "localization") continue;
                directories.Enqueue((child, depth + 1));
            }
        }
        var ranked = candidates.OrderByDescending(candidate => candidate.Score).ThenBy(candidate => candidate.Path.Length).ToArray();
        foreach (var (file, _) in ranked.Take(8))
        {
            using var icon = Icon.ExtractIcon(file, 0, 32);
            if (icon != null) return file;
        }
        return null;

        static string Normalize(string value) => string.Concat(value.Where(char.IsLetterOrDigit)).ToLowerInvariant();
    }

    private static IEnumerable<(string Key, string Value)> ReadSteamFields(string path)
    {
        if (new FileInfo(path).Length > 4 * 1024 * 1024) yield break;
        foreach (string line in File.ReadLines(path))
        {
            var match = SteamField.Match(line);
            if (match.Success) yield return (match.Groups["key"].Value,
                match.Groups["value"].Value.Replace("\\\\", "\\").Replace("\\\"", "\""));
        }
    }

    private static void DiscoverEpicGames(List<ShortcutBarItem> games)
    {
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "Epic", "EpicGamesLauncher", "Data", "Manifests");
        if (!Directory.Exists(folder)) return;
        try
        {
            foreach (string file in Directory.EnumerateFiles(folder, "*.item"))
                TryAddEpicGame(games, file);
        }
        catch (Exception ex) when (WindowsCardActions.IsWindowsError(ex)) { Debug.WriteLine(ex.Message); }
    }

    private static void TryAddEpicGame(List<ShortcutBarItem> games, string file)
    {
        try
        {
            if (new FileInfo(file).Length > 1024 * 1024) return;
            using var document = JsonDocument.Parse(File.ReadAllText(file));
            var fields = document.RootElement;
            if (Flag("bIsIncompleteInstall") || Flag("bIsDLC") || fields.TryGetProperty("bIsExecutable", out var runnable) &&
                runnable.ValueKind == JsonValueKind.False) return;
            string? name = Text("DisplayName"), install = Text("InstallLocation"), executable = Text("LaunchExecutable");
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrEmpty(install) || string.IsNullOrEmpty(executable) ||
                !Path.IsPathFullyQualified(install) || Path.IsPathRooted(executable)) return;
            string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(install)) + Path.DirectorySeparatorChar;
            string target = Path.GetFullPath(Path.Combine(root, executable));
            if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !File.Exists(target) ||
                !Path.GetExtension(target).Equals(".exe", StringComparison.OrdinalIgnoreCase)) return;
            string iconPath = target;
            string? appId = Text("AppName"), catalogId = Text("CatalogItemId"), scope = Text("CatalogNamespace");
            if (IsEpicId(appId))
            {
                string launchId = IsEpicId(catalogId) && IsEpicId(scope) ? $"{scope}%3A{catalogId}%3A{appId}" : appId!;
                target = EpicGamePrefix + launchId + EpicGameQuery;
            }
            games.Add(new ShortcutBarItem { Name = name, Target = target, IconSourcePath = iconPath });

            bool Flag(string key) => fields.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.True;
            string? Text(string key) => fields.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString() : null;
        }
        catch (Exception ex) when (ex is JsonException || WindowsCardActions.IsWindowsError(ex)) { Debug.WriteLine(ex.Message); }
    }

    private delegate bool WindowCallback(nint window, nint data);
    [DllImport("user32.dll")] private static extern bool EnumWindows(WindowCallback callback, nint data);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint window);
    [DllImport("user32.dll")] private static extern bool IsIconic(nint window);
    [DllImport("user32.dll")] private static extern bool ShowWindowAsync(nint window, int command);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(nint window);
    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern nint GetShellWindow();
    [DllImport("user32.dll")] private static extern nint GetWindow(nint window, uint command);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint window, out uint processId);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowLong(nint window, int index);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(nint window, StringBuilder text, int count);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(nint window, uint property, out int value, int size);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int GetApplicationUserModelId(nint process, ref uint length, StringBuilder applicationId);
}
