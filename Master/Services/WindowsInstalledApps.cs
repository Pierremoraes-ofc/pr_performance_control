using System.Diagnostics;
using System.Runtime.InteropServices;
using Master.Models;

namespace Master.Services;

internal static class WindowsInstalledApps
{
    private const string Folder = "shell:AppsFolder";
    internal const string Prefix = Folder + "\\";

    internal static bool IsTarget(string target)
    {
        if (!target.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) return false;
        var id = target.AsSpan(Prefix.Length);
        return id.Length is > 0 and <= 200 && id.IndexOfAny('\\', '/', '"') < 0 &&
            id.ToString().All(character => !char.IsControl(character));
    }

    internal static IReadOnlyList<ShortcutBarItem> List()
    {
        var applications = new List<ShortcutBarItem>();
        var type = Type.GetTypeFromProgID("Shell.Application");
        if (type == null) return applications;
        dynamic? shell = null, folder = null, items = null;
        try
        {
            shell = Activator.CreateInstance(type);
            if (shell == null) return applications;
            folder = shell.NameSpace(Folder);
            if (folder == null) return applications;
            items = folder.Items();
            if (items == null) return applications;
            int count = items.Count;
            for (int index = 0; index < count; index++)
            {
                dynamic? item = items.Item(index);
                if (item == null) continue;
                try
                {
                    string title = item.Name;
                    string id = item.Path;
                    if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(id)) continue;
                    string appTarget = id.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase) ? id : Prefix + id;
                    if (IsTarget(appTarget)) applications.Add(new ShortcutBarItem { Name = title, Target = appTarget });
                    else if (ShortcutTargets.IsValid(id)) applications.Add(new ShortcutBarItem { Name = title, Target = id });
                }
                finally { Release(item); }
            }
        }
        finally
        {
            Release(items);
            Release(folder);
            Release(shell);
        }
        return applications.DistinctBy(app => app.Target, StringComparer.OrdinalIgnoreCase)
            .OrderBy(app => app.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    internal static void Open(string target)
    {
        var info = new ProcessStartInfo(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),
            "explorer.exe")) { UseShellExecute = false };
        info.ArgumentList.Add(target);
        using var process = Process.Start(info);
    }

    private static void Release(object? com)
    {
        if (com != null && Marshal.IsComObject(com)) Marshal.ReleaseComObject(com);
    }
}
