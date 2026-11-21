using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Master.Services.Hardware
{
    internal sealed record CpuRule(
        int Family, int Model, int Stepping, int DisplayFamily, int DisplayModel,
        int Cores, int L2, int L3, string Vendor, string Pattern, int PatternWeight,
        string Codename, string Technology);

    internal sealed class HardwareDatabase
    {
        public static HardwareDatabase Instance => _shared.Value;
        private static readonly Lazy<HardwareDatabase> _shared = new(() => new HardwareDatabase());
        private readonly CpuRule[] _cpuRules = Array.Empty<CpuRule>();

        private HardwareDatabase()
        {
            try
            {
                _cpuRules = ReadJson<CpuRule[]>("cpu-identities.json.gz") ?? Array.Empty<CpuRule>();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[HardwareDatabase] Falha ao carregar cpu-identities: {ex.Message}");
            }
        }

        private static Stream? OpenResource(string name, bool compressed)
        {
            string localPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", name);
            Stream? stream = null;
            if (File.Exists(localPath))
            {
                stream = new FileStream(localPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            }
            else
            {
                stream = Assembly.GetExecutingAssembly().GetManifestResourceStream($"Master.Data.{name}")
                         ?? Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
            }

            if (stream == null) return null;
            return compressed ? new GZipStream(stream, CompressionMode.Decompress) : stream;
        }

        private static T? ReadJson<T>(string name, bool compressed = true)
        {
            using var stream = OpenResource(name, compressed);
            if (stream == null) return default;
            return JsonSerializer.Deserialize<T>(stream);
        }

        public (string Codename, string Technology) MatchCpu(string name, string vendor, uint signature, int cores = 0)
        {
            if (_cpuRules.Length == 0) return ("", "");

            var family = (int)(signature >> 8 & 15);
            var model = (int)(signature >> 4 & 15);
            var stepping = (int)(signature & 15);
            var displayFamily = family == 15 ? family + (int)(signature >> 20 & 255) : family;
            var displayModel = family is 6 or 15 ? model | (int)(signature >> 16 & 15) << 4 : model;

            var matches = new List<(CpuRule Rule, int Score)>();
            foreach (var rule in _cpuRules)
            {
                if (!string.Equals(rule.Vendor, vendor, StringComparison.OrdinalIgnoreCase) ||
                    rule.Codename.StartsWith("Unknown", StringComparison.OrdinalIgnoreCase)) continue;

                if (rule.Model < 0 && rule.DisplayModel < 0) continue;
                if (rule.Family >= 0 && rule.Family != family ||
                    rule.Model >= 0 && rule.Model != model ||
                    rule.Stepping >= 0 && rule.Stepping != stepping ||
                    rule.DisplayFamily >= 0 && rule.DisplayFamily != displayFamily ||
                    rule.DisplayModel >= 0 && rule.DisplayModel != displayModel) continue;

                var normalizedPattern = RemoveTrademarks(rule.Pattern);
                if (normalizedPattern.Length > 0 && !MatchCpuPattern(RemoveTrademarks(name), normalizedPattern)) continue;

                var specificity = new[] { rule.Family, rule.Model, rule.Stepping, rule.DisplayFamily, rule.DisplayModel }.Count(n => n >= 0);
                var score = rule.PatternWeight * 20 + normalizedPattern.Count(char.IsLetterOrDigit) + specificity * 2 + (cores > 0 && rule.Cores == cores ? 1 : 0);
                matches.Add((rule, score));
            }

            if (matches.Count == 0) return ("", "");
            var best = matches.Max(m => m.Score);
            var bestRule = matches.First(m => m.Score == best).Rule;
            return (bestRule.Codename ?? "", bestRule.Technology ?? "");
        }

        private static string RemoveTrademarks(string text) =>
            Regex.Replace(text.Replace("®", "").Replace("™", ""), @"\((?:r|tm)\)", "", RegexOptions.IgnoreCase);

        private static bool MatchCpuPattern(string name, string pattern)
        {
            try
            {
                var regex = new System.Text.StringBuilder();
                for (var i = 0; i < pattern.Length; i++)
                {
                    if (pattern[i] == '#') regex.Append("[0-9]");
                    else if (pattern[i] == '.') regex.Append('.');
                    else if (pattern[i] == '[' && pattern.IndexOf(']', i + 1) is var end && end > i)
                    {
                        regex.Append('[').Append(Regex.Escape(pattern[(i + 1)..end])).Append(']');
                        i = end;
                    }
                    else regex.Append(Regex.Escape(pattern[i].ToString()));
                }
                return Regex.IsMatch(name, regex.ToString(), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50));
            }
            catch
            {
                return false;
            }
        }
    }
}
