using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;

namespace Master.Services;

internal static partial class FiveMGameProcess
{
    [GeneratedRegex(@"^FiveM(?<instance>_cl[0-9]+)?(?:_b[0-9]+)?_(?:GTA|Game)Process$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RendererName();

    internal static bool IsLauncher(string name) =>
        Path.GetFileNameWithoutExtension(name).Equals("FiveM", StringComparison.OrdinalIgnoreCase);

    internal static bool IsRenderer(string name) =>
        RendererName().IsMatch(Path.GetFileNameWithoutExtension(name.Trim('"')));

    internal static string Instance(string name) =>
        RendererName().Match(Path.GetFileNameWithoutExtension(name)).Groups["instance"].Value;

    internal static GameTarget? FindRenderer(string instance = "")
    {
        var processes = Process.GetProcesses();
        try
        {
            using var current = Process.GetCurrentProcess();
            var candidates = new List<(bool HasWindow, GameTarget Target)>();
            foreach (var process in processes)
            {
                try
                {
                    string name = process.ProcessName;
                    if (!IsRenderer(name) || process.SessionId != current.SessionId ||
                        !Instance(name).Equals(instance, StringComparison.OrdinalIgnoreCase)) continue;
                    string title = process.MainWindowTitle;
                    candidates.Add((process.MainWindowHandle != IntPtr.Zero,
                        new GameTarget(process.Id, name, string.IsNullOrWhiteSpace(title) ? "FiveM • jogo" : title,
                            process.StartTime.ToUniversalTime())));
                }
                catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or UnauthorizedAccessException) { }
            }
            return candidates.OrderByDescending(item => item.HasWindow)
                .ThenByDescending(item => item.Target.StartTimeUtc).FirstOrDefault().Target;
        }
        finally
        {
            foreach (var process in processes) process.Dispose();
        }
    }
}
