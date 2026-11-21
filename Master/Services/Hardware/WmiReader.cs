using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Management;

namespace Master.Services.Hardware
{
    internal sealed class WmiRow
    {
        private readonly Dictionary<string, object?> _values;

        public WmiRow(Dictionary<string, object?> values)
        {
            _values = values;
        }

        public string Text(string key)
        {
            if (!_values.TryGetValue(key, out var value) || value is null) return "";
            var text = value is Array a ? string.Join(" / ", a.Cast<object>()) : Convert.ToString(value, CultureInfo.InvariantCulture);
            return string.IsNullOrWhiteSpace(text) ? "" : text.Trim().Trim('\0');
        }

        public ulong Number(string key) => ulong.TryParse(Text(key), out var value) ? value : 0;
        public bool Has(string key) => !string.IsNullOrEmpty(Text(key));
    }

    internal sealed class WmiReader : IDisposable
    {
        public List<string> Issues { get; } = new();

        public List<WmiRow> Read(string className, params string[] properties)
        {
            var rows = new List<WmiRow>();
            try
            {
                string query = properties != null && properties.Length > 0
                    ? $"SELECT {string.Join(", ", properties)} FROM {className}"
                    : $"SELECT * FROM {className}";

                using var searcher = new ManagementObjectSearcher(query);
                using var collection = searcher.Get();

                foreach (ManagementObject obj in collection)
                {
                    try
                    {
                        var values = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                        if (properties != null && properties.Length > 0)
                        {
                            foreach (var prop in properties)
                            {
                                try
                                {
                                    values[prop] = obj[prop];
                                }
                                catch
                                {
                                    values[prop] = null;
                                }
                            }
                        }
                        else
                        {
                            foreach (var p in obj.Properties)
                            {
                                values[p.Name] = p.Value;
                            }
                        }
                        rows.Add(new WmiRow(values));
                    }
                    finally
                    {
                        obj.Dispose();
                    }
                }
            }
            catch (Exception ex)
            {
                Issues.Add($"{className}: {ex.Message}");
            }
            return rows;
        }

        public void Dispose()
        {
        }
    }
}
