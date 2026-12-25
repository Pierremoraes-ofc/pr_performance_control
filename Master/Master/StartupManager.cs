using Microsoft.Win32;
using System.IO;

namespace Master;

public static class StartupManager
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "PR Performance Control";
    private const string LegacyName = "Master";

    internal static string Command(string executable) => $"\"{executable}\"";

    internal static bool UsesLegacyEntry(string? command, string executable) =>
        !string.IsNullOrWhiteSpace(command) &&
        string.Equals(Path.GetFileName(command.Trim().Trim('"')), Path.GetFileName(executable), StringComparison.OrdinalIgnoreCase);

    public static void Enable() => Set(true);
    public static void Disable() => Set(false);

    internal static bool IsRegistrationError(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or InvalidOperationException or System.Security.SecurityException;

    internal static bool EnsureRegistration(bool requested)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        string? current = key?.GetValue(AppName) as string;
        bool legacy = UsesLegacyEntry(key?.GetValue(LegacyName) as string, Application.ExecutablePath);
        if (!requested && !legacy && string.IsNullOrWhiteSpace(current)) return false;
        if (legacy || string.IsNullOrWhiteSpace(current) ||
            !current.StartsWith('"') || !File.Exists(current.Trim('"')))
            Enable();
        return true;
    }

    private static void Set(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey, writable: true);
        if (key == null) throw new InvalidOperationException("O Windows não abriu a chave de inicialização do usuário.");
        if (enabled) key.SetValue(AppName, Command(Application.ExecutablePath), RegistryValueKind.String);
        else key.DeleteValue(AppName, throwOnMissingValue: false);
        if (UsesLegacyEntry(key.GetValue(LegacyName) as string, Application.ExecutablePath))
            key.DeleteValue(LegacyName, throwOnMissingValue: false);
    }
}
