using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Master
{
    public static class LanguageManager
    {
        private static Dictionary<string, string>? _flat;

        public static void Load(string language)
        {
            AppPaths.EnsureDirectories();

            string path = Path.Combine(AppPaths.Language, $"{language}.json");
            if (!File.Exists(path) && Directory.Exists(AppPaths.Language))
            {
                var match = Directory.GetFiles(AppPaths.Language, $"{language}*.json").FirstOrDefault();
                if (match != null) path = match;
            }

            if (!File.Exists(path))
                return;

            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(path));
                _flat = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                FlattenJson(doc.RootElement, "", _flat);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LanguageManager] Erro ao carregar '{language}': {ex.Message}");
            }
        }

        public static string Get(string key)
        {
            if (_flat == null)
                return key;

            return _flat.TryGetValue(key, out var value)
                ? value
                : key;
        }

        private static void FlattenJson(
            JsonElement element,
            string prefix,
            Dictionary<string, string> dict)
        {
            foreach (var prop in element.EnumerateObject())
            {
                string currentKey =
                    string.IsNullOrEmpty(prefix)
                    ? prop.Name
                    : $"{prefix}.{prop.Name}";

                if (prop.Value.ValueKind == JsonValueKind.Object)
                {
                    FlattenJson(prop.Value, currentKey, dict);
                }
                else
                {
                    dict[currentKey] = prop.Value.ToString();
                }
            }
        }
    }
}
