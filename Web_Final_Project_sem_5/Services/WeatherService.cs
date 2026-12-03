using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;

namespace Web_Final_Project_sem_5.Services
{
    public class WeatherData
    {
        public string City { get; set; } = "Farm Area";
        public double Temperature { get; set; }
        public int Humidity { get; set; }
        public double WindSpeed { get; set; }
        public string Condition { get; set; } = "Clear Sky";
        public int RainProbability { get; set; }
        public string IconClass { get; set; } = "bi-sun-fill";
        public DateTime FetchedAt { get; set; } = DateTime.UtcNow;
    }

    public interface IWeatherService
    {
        Task<WeatherData> GetWeatherForLocationAsync(string location);
    }

    public class WeatherService : IWeatherService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IMemoryCache _cache;
        private readonly ILogger<WeatherService> _logger;

        public WeatherService(IHttpClientFactory httpClientFactory, IMemoryCache cache, ILogger<WeatherService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _cache = cache;
            _logger = logger;
        }

        public async Task<WeatherData> GetWeatherForLocationAsync(string location)
        {
            var cleanLocation = string.IsNullOrWhiteSpace(location) ? "Lahore" : location.Trim();
            var cacheKey = $"Weather_{cleanLocation.ToLowerInvariant()}";

            if (_cache.TryGetValue(cacheKey, out WeatherData? cachedWeather) && cachedWeather != null)
            {
                return cachedWeather;
            }

            try
            {
                var client = _httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(5);

                // Open-Meteo Geocoding to get latitude & longitude
                var geoUrl = $"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(cleanLocation)}&count=1&language=en&format=json";
                var geoResp = await client.GetAsync(geoUrl);
                if (geoResp.IsSuccessStatusCode)
                {
                    using var geoStream = await geoResp.Content.ReadAsStreamAsync();
                    using var geoDoc = await JsonDocument.ParseAsync(geoStream);
                    if (geoDoc.RootElement.TryGetProperty("results", out var results) && results.GetArrayLength() > 0)
                    {
                        var first = results[0];
                        double lat = first.GetProperty("latitude").GetDouble();
                        double lon = first.GetProperty("longitude").GetDouble();
                        string resolvedName = first.GetProperty("name").GetString() ?? cleanLocation;

                        var forecastUrl = $"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}&current=temperature_2m,relative_humidity_2m,precipitation_probability,weather_code,wind_speed_10m";
                        var forecastResp = await client.GetAsync(forecastUrl);
                        if (forecastResp.IsSuccessStatusCode)
                        {
                            using var forecastStream = await forecastResp.Content.ReadAsStreamAsync();
                            using var forecastDoc = await JsonDocument.ParseAsync(forecastStream);
                            var current = forecastDoc.RootElement.GetProperty("current");

                            double temp = current.GetProperty("temperature_2m").GetDouble();
                            int humidity = current.GetProperty("relative_humidity_2m").GetInt32();
                            int rainProb = current.TryGetProperty("precipitation_probability", out var rp) ? rp.GetInt32() : 10;
                            double wind = current.GetProperty("wind_speed_10m").GetDouble();
                            int code = current.GetProperty("weather_code").GetInt32();

                            var (condition, icon) = MapWeatherCode(code);

                            var weather = new WeatherData
                            {
                                City = resolvedName,
                                Temperature = Math.Round(temp, 1),
                                Humidity = humidity,
                                WindSpeed = Math.Round(wind, 1),
                                RainProbability = rainProb,
                                Condition = condition,
                                IconClass = icon,
                                FetchedAt = DateTime.UtcNow
                            };

                            _cache.Set(cacheKey, weather, TimeSpan.FromMinutes(20));
                            return weather;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to fetch live weather for {Location}, using fallback", location);
            }

            // Fallback reliable data
            var fallback = new WeatherData
            {
                City = cleanLocation,
                Temperature = 26.5,
                Humidity = 45,
                WindSpeed = 12.0,
                RainProbability = 15,
                Condition = "Partly Cloudy",
                IconClass = "bi-cloud-sun-fill",
                FetchedAt = DateTime.UtcNow
            };
            _cache.Set(cacheKey, fallback, TimeSpan.FromMinutes(10));
            return fallback;
        }

        private static (string Condition, string Icon) MapWeatherCode(int code)
        {
            return code switch
            {
                0 => ("Clear Sky", "bi-sun-fill"),
                1 or 2 => ("Mainly Clear / Partly Cloudy", "bi-cloud-sun-fill"),
                3 => ("Overcast", "bi-clouds-fill"),
                45 or 48 => ("Foggy", "bi-cloud-fog-fill"),
                51 or 53 or 55 => ("Drizzle", "bi-cloud-drizzle-fill"),
                61 or 63 or 65 => ("Rain", "bi-cloud-rain-fill"),
                71 or 73 or 75 => ("Snow", "bi-snow"),
                80 or 81 or 82 => ("Rain Showers", "bi-cloud-rain-heavy-fill"),
                95 => ("Thunderstorm", "bi-cloud-lightning-rain-fill"),
                _ => ("Clear Sky", "bi-sun-fill")
            };
        }
    }
}
