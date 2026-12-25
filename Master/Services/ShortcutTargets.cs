using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using Master.Models;

namespace Master.Services;

internal static class ShortcutTargets
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ShellFileInfo
    {
        public IntPtr Icon;
        public int Index;
        public uint Attributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string DisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string TypeName;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "SHGetFileInfoW", ExactSpelling = true)]
    private static extern IntPtr GetFileInfo(string path, uint attributes, out ShellFileInfo info, uint size, uint flags);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHParseDisplayName(string name, nint binding, out nint item, uint mask, out uint attributes);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "SHGetFileInfoW", ExactSpelling = true)]
    private static extern nint GetItemInfo(nint item, uint attributes, out ShellFileInfo info, uint size, uint flags);

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr icon);

    internal static bool IsWebAddress(string target) =>
        Uri.TryCreate(target, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" &&
        uri.Host.Length != 0 && string.IsNullOrEmpty(uri.UserInfo);

    public static bool IsValid(string target)
    {
        if (IsWebAddress(target)) return true;
        if (!Path.IsPathFullyQualified(target) || target.StartsWith(@"\\?\") || target.StartsWith(@"\\.\")) return false;
        if (Directory.Exists(target)) return true;
        string type = Path.GetExtension(target).ToLowerInvariant();
        return File.Exists(target) && type is ".exe" or ".lnk" or ".url" or ".appref-ms";
    }

    public static void Open(string target)
    {
        if (!IsValid(target)) throw new IOException("O destino do atalho está indisponível ou é inválido.");
        var info = new ProcessStartInfo(target) { UseShellExecute = true };
        if (Path.IsPathFullyQualified(target) && File.Exists(target) && Path.GetDirectoryName(target) is string folder)
            info.WorkingDirectory = folder;
        using var process = Process.Start(info);
    }

    public static string ImportImage(string path)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length > 25 * 1024 * 1024) throw new IOException("A imagem precisa ter até 25 MB.");
        using var bitmap = LoadImage(stream, Path.GetExtension(path).Equals(".ico", StringComparison.OrdinalIgnoreCase));
        using var buffer = new MemoryStream();
        bitmap.Save(buffer, ImageFormat.Png);
        return Convert.ToBase64String(buffer.ToArray());
    }

    private static Bitmap LoadImage(Stream stream, bool isIcon)
    {
        if (isIcon)
        {
            using var icon = new Icon(stream, 128, 128);
            return icon.ToBitmap();
        }

        using var source = Image.FromStream(stream);
        float ratio = Math.Min(128f / source.Width, 128f / source.Height);
        int width = Math.Max(1, (int)Math.Round(source.Width * ratio));
        int height = Math.Max(1, (int)Math.Round(source.Height * ratio));
        var bitmap = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        graphics.DrawImage(source, 0, 0, width, height);
        return bitmap;
    }

    public static Bitmap? LoadIcon(ShortcutBarItem item, bool allowInstalledApp = false)
    {
        if (item.IconPng is { Length: > 0 and < 262144 })
        {
            try
            {
                using var stream = new MemoryStream(Convert.FromBase64String(item.IconPng));
                return LoadImage(stream, false);
            }
            catch (Exception ex) when (ex is ArgumentException or FormatException or ExternalException) { }
        }

        try
        {
            string source = item.IconSourcePath ?? item.Target;
            if (File.Exists(source) && Path.GetExtension(source).Equals(".exe", StringComparison.OrdinalIgnoreCase))
            {
                using var executableIcon = Icon.ExtractIcon(source, 0, 64);
                if (executableIcon != null) return executableIcon.ToBitmap();
            }

            if (IsWebAddress(item.Target)) return null;
            const uint shellIcon = 0x100;
            var size = (uint)Marshal.SizeOf<ShellFileInfo>();
            ShellFileInfo result;
            if (allowInstalledApp && WindowsInstalledApps.IsTarget(item.Target))
            {
                const uint fromIdList = 0x8;
                if (SHParseDisplayName(item.Target, 0, out nint id, 0, out _) < 0 || id == 0) return null;
                try { GetItemInfo(id, 0, out result, size, shellIcon | fromIdList); }
                finally { Marshal.FreeCoTaskMem(id); }
            }
            else
            {
                if (!IsValid(item.Target)) return null;
                GetFileInfo(item.Target, 0, out result, size, shellIcon);
            }
            if (result.Icon == IntPtr.Zero) return null;
            try
            {
                using var icon = Icon.FromHandle(result.Icon);
                return icon.ToBitmap();
            }
            finally { DestroyIcon(result.Icon); }
        }
        catch (Exception ex) when (ex is ArgumentException or Win32Exception or IOException or UnauthorizedAccessException or ExternalException)
        {
            return null;
        }
    }
}
