using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace Master.Services
{
    public class WeatherDayData
    {
        public DateTime Date { get; set; }
        public string DayName { get; set; } = "";
        public float TempMax { get; set; }
        public float TempMin { get; set; }
        public int PrecipitationProbability { get; set; } // 0 a 100%
        public int WeatherCode { get; set; } // WMO Code
        public string ConditionText { get; set; } = "Ensolarado";
    }

    public class WeatherForecastData
    {
        public string City { get; set; } = "Local";
        internal bool HasResolvedLocation { get; set; }
        public DateTime LastUpdated { get; set; } = DateTime.MinValue;
        public List<WeatherDayData> Days { get; set; } = new();
    }

    public static class WeatherService
    {
        private static readonly HttpClient _httpClient = new() { Timeout = TimeSpan.FromSeconds(8) };
        private static WeatherForecastData? _cachedData = null;
        private static DateTime _lastFetchTime = DateTime.MinValue;
        private static string _lastRequestedCity = "";
        private static bool _isFetching = false;

        internal static WeatherForecastData? GetActualForecast(string city) =>
            string.Equals(_lastRequestedCity, city, StringComparison.OrdinalIgnoreCase) && _cachedData is { HasResolvedLocation: true }
                ? _cachedData : null;

        public static WeatherForecastData GetCachedOrFallback(string configuredCity, int daysCount)
        {
            if (_cachedData != null && _cachedData.Days.Count > 0)
            {
                // Se o cache tiver mais de 45 minutos ou a cidade mudou, dispara refresh em background
                if ((DateTime.Now - _lastFetchTime).TotalMinutes >= 45 || !string.Equals(_lastRequestedCity, configuredCity, StringComparison.OrdinalIgnoreCase))
                {
                    _ = FetchWeatherAsync(configuredCity);
                }
                return _cachedData;
            }

            // Se ainda não buscou, dispara a primeira busca assíncrona
            _ = FetchWeatherAsync(configuredCity);

            // Retorna dados iniciais estimados enquanto carrega da rede
            return GenerateFallbackForecast(configuredCity, daysCount);
        }

        public static async Task<WeatherForecastData?> FetchWeatherAsync(string configuredCity, bool requireResolvedLocation = false)
        {
            if (_isFetching) return _cachedData;
            _isFetching = true;

            try
            {
                double lat = -23.5505;
                double lon = -46.6333;
                string cityName = "São Paulo";
                bool locationResolved = false;

                if (string.IsNullOrWhiteSpace(configuredCity))
                {
                    // 1. Geolocalização automática por IP
                    try
                    {
                        string ipJson = await _httpClient.GetStringAsync("http://ip-api.com/json/?fields=status,city,lat,lon");
                        using var doc = JsonDocument.Parse(ipJson);
                        var root = doc.RootElement;
                        if (root.TryGetProperty("status", out var status) && status.GetString() == "success")
                        {
                            lat = root.GetProperty("lat").GetDouble();
                            lon = root.GetProperty("lon").GetDouble();
                            cityName = root.GetProperty("city").GetString() ?? "Local";
                            locationResolved = true;
                        }
                    }
                    catch
                    {
                        // Fallback de coordenadas se o IP-API falhar
                        lat = -23.5505;
                        lon = -46.6333;
                        cityName = "Local";
                    }
                }
                else
                {
                    // 2. Busca coordenadas da cidade via Open-Meteo Geocoding
                    try
                    {
                        string geoUrl = $"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(configuredCity)}&count=1&language=pt&format=json";
                        string geoJson = await _httpClient.GetStringAsync(geoUrl);
                        using var doc = JsonDocument.Parse(geoJson);
                        var root = doc.RootElement;
                        if (root.TryGetProperty("results", out var results) && results.GetArrayLength() > 0)
                        {
                            var first = results[0];
                            lat = first.GetProperty("latitude").GetDouble();
                            lon = first.GetProperty("longitude").GetDouble();
                            cityName = first.GetProperty("name").GetString() ?? configuredCity;
                            locationResolved = true;
                        }
                        else
                        {
                            cityName = configuredCity;
                        }
                    }
                    catch
                    {
                        cityName = configuredCity;
                    }
                }

                if (requireResolvedLocation && !locationResolved) return GetActualForecast(configuredCity);

                // 3. Consulta a previsão de 7 dias via Open-Meteo API
                string url = string.Format(CultureInfo.InvariantCulture,
                    "https://api.open-meteo.com/v1/forecast?latitude={0:0.0000}&longitude={1:0.0000}&daily=weathercode,temperature_2m_max,temperature_2m_min,precipitation_probability_max&timezone=auto",
                    lat, lon);

                string forecastJson = await _httpClient.GetStringAsync(url);
                using var forecastDoc = JsonDocument.Parse(forecastJson);
                var fRoot = forecastDoc.RootElement;

                if (fRoot.TryGetProperty("daily", out var daily))
                {
                    var times = daily.GetProperty("time");
                    var codes = daily.GetProperty("weathercode");
                    var maxTemps = daily.GetProperty("temperature_2m_max");
                    var minTemps = daily.GetProperty("temperature_2m_min");
                    var precipProbs = daily.GetProperty("precipitation_probability_max");

                    var result = new WeatherForecastData
                    {
                        City = cityName,
                        HasResolvedLocation = locationResolved,
                        LastUpdated = DateTime.Now
                    };

                    int len = times.GetArrayLength();
                    for (int i = 0; i < len && i < 7; i++)
                    {
                        DateTime dt = DateTime.TryParse(times[i].GetString(), out var parsed) ? parsed : DateTime.Today.AddDays(i);
                        float maxT = (float)maxTemps[i].GetDouble();
                        float minT = (float)minTemps[i].GetDouble();
                        int code = codes[i].GetInt32();
                        int pp = precipProbs[i].GetInt32();

                        string dayName = (i == 0) ? "Hoje" : dt.ToString("ddd", new CultureInfo("pt-BR")).ToUpperInvariant().Replace(".", "");

                        result.Days.Add(new WeatherDayData
                        {
                            Date = dt,
                            DayName = dayName,
                            TempMax = maxT,
                            TempMin = minT,
                            WeatherCode = code,
                            PrecipitationProbability = pp,
                            ConditionText = GetWmoDescription(code)
                        });
                    }

                    _cachedData = result;
                    _lastFetchTime = DateTime.Now;
                    _lastRequestedCity = configuredCity;
                    return result;
                }
            }
            catch
            {
                // Silencioso em caso de erro de rede
            }
            finally
            {
                _isFetching = false;
            }

            return _cachedData;
        }

        private static string GetWmoDescription(int code)
        {
            return code switch
            {
                0 => "Ensolarado",
                1 or 2 => "Parcialmente Nublado",
                3 => "Nublado",
                45 or 48 => "Nevoeiro",
                51 or 53 or 55 => "Chuvisco",
                61 or 63 or 65 => "Chuva",
                71 or 73 or 75 => "Neve",
                80 or 81 or 82 => "Pancadas de Chuva",
                95 or 96 or 99 => "Tempestade",
                _ => "Estável"
            };
        }

        private static WeatherForecastData GenerateFallbackForecast(string city, int daysCount)
        {
            var data = new WeatherForecastData
            {
                City = string.IsNullOrWhiteSpace(city) ? "Local" : city,
                LastUpdated = DateTime.Now
            };

            var rand = new Random();
            for (int i = 0; i < Math.Clamp(daysCount, 1, 7); i++)
            {
                DateTime dt = DateTime.Today.AddDays(i);
                string dayName = (i == 0) ? "Hoje" : dt.ToString("ddd", new CultureInfo("pt-BR")).ToUpperInvariant().Replace(".", "");
                data.Days.Add(new WeatherDayData
                {
                    Date = dt,
                    DayName = dayName,
                    TempMax = 24f + rand.Next(-3, 4),
                    TempMin = 16f + rand.Next(-2, 3),
                    WeatherCode = (i % 3 == 0) ? 61 : ((i % 2 == 0) ? 2 : 0),
                    PrecipitationProbability = (i % 3 == 0) ? 80 : 15,
                    ConditionText = (i % 3 == 0) ? "Chuva" : "Ensolarado"
                });
            }
            return data;
        }
    }
}
