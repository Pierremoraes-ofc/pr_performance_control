using System;
using System.IO;
using System.Windows.Forms;

namespace Master
{
    public static class AppPaths
    {
        public static readonly string Root = Application.StartupPath;

        public static readonly string Preferences = Path.Combine(Root, "Preferences");

        public static readonly string Language = Path.Combine(Preferences, "Language");

        public static readonly string Settings = Path.Combine(Preferences, "settings.json");

        public static void EnsureDirectories()
        {
            try
            {
                if (!Directory.Exists(Preferences))
                    Directory.CreateDirectory(Preferences);

                if (!Directory.Exists(Language))
                    Directory.CreateDirectory(Language);
            }
            catch { }
        }
    }
}
