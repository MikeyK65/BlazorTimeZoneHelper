using System.Net.Http.Json;
using System.Text.Json.Serialization;
using BlazorTimeZoneHelper.Models;

namespace BlazorTimeZoneHelper.Services;

public class WeatherService
{
    private readonly HttpClient _httpClient;
    
    // Major city coordinates for each timezone, keyed by IANA ID
    private readonly Dictionary<string, (double Lat, double Lon, string City)> _timezoneLocations = new()
    {
        { "Europe/London", (51.5074, -0.1278, "London") },
        { "America/New_York", (40.7128, -74.0060, "New York") },
        { "Europe/Madrid", (40.4168, -3.7038, "Madrid") },
        { "Australia/Sydney", (-33.8688, 151.2093, "Sydney") },
        { "Europe/Warsaw", (52.2297, 21.0122, "Warsaw") },
        { "Asia/Kolkata", (28.6139, 77.2090, "New Delhi") },
        { "America/Los_Angeles", (34.0522, -118.2437, "Los Angeles") },
        { "America/Chicago", (41.8781, -87.6298, "Chicago") },
        { "America/Denver", (39.7392, -104.9903, "Denver") },
        { "Asia/Shanghai", (39.9042, 116.4074, "Beijing") },
        { "Asia/Tokyo", (35.6762, 139.6503, "Tokyo") },
        { "Asia/Singapore", (1.3521, 103.8198, "Singapore") },
        { "Europe/Paris", (48.8566, 2.3522, "Paris") },
        { "Europe/Berlin", (52.5200, 13.4050, "Berlin") },
        { "Europe/Kyiv", (50.4501, 30.5234, "Kyiv") },
        { "Europe/Kiev", (50.4501, 30.5234, "Kyiv") },
        { "Europe/Moscow", (55.7558, 37.6173, "Moscow") },
        { "Asia/Dubai", (25.2048, 55.2708, "Dubai") },
        { "Africa/Cairo", (30.0444, 31.2357, "Cairo") },
        { "Africa/Johannesburg", (-26.2041, 28.0473, "Johannesburg") },
        { "Pacific/Auckland", (-36.8485, 174.7633, "Auckland") }
    };

    public WeatherService(HttpClient httpClient)
    {
        _httpClient = httpClient;
        _httpClient.BaseAddress = new Uri("https://api.open-meteo.com/");
    }

    public async Task<WeatherData> GetWeatherForTimeZoneAsync(string timeZoneId)
    {
        var weatherData = new WeatherData
        {
            LocationName = "Unknown Location",
            TimeZoneId = timeZoneId,
            IsLoading = true
        };

        try
        {
            // Get location for this timezone
            if (!_timezoneLocations.TryGetValue(timeZoneId, out var location))
            {
                // No coordinates for this zone: name the city from its IANA ID ("America/Sao_Paulo" -> "Sao Paulo").
                var cityName = timeZoneId[(timeZoneId.LastIndexOf('/') + 1)..].Replace('_', ' ');

                weatherData.LocationName = cityName;
                weatherData.HasError = true;
                weatherData.IsLoading = false;
                return weatherData;
            }

            weatherData.LocationName = location.City;
            weatherData.Latitude = location.Lat;
            weatherData.Longitude = location.Lon;

            // Call Open-Meteo API
            var url = $"v1/forecast?latitude={location.Lat}&longitude={location.Lon}" +
                      $"&current=temperature_2m,relative_humidity_2m,precipitation,weather_code,wind_speed_10m" +
                      $"&temperature_unit=celsius&wind_speed_unit=kmh";

            var response = await _httpClient.GetFromJsonAsync<OpenMeteoResponse>(url);

            if (response?.Current != null)
            {
                weatherData.Temperature = response.Current.Temperature;
                weatherData.WeatherCode = response.Current.WeatherCode;
                weatherData.WindSpeed = response.Current.WindSpeed;
                weatherData.Humidity = response.Current.Humidity;
                weatherData.Precipitation = response.Current.Precipitation;
                weatherData.LocalTime = response.Current.Time;
                weatherData.IsLoading = false;
                weatherData.HasError = false;
            }
            else
            {
                weatherData.HasError = true;
                weatherData.IsLoading = false;
            }
        }
        catch
        {
            weatherData.HasError = true;
            weatherData.IsLoading = false;
        }

        return weatherData;
    }

    // Open-Meteo API response models
    private class OpenMeteoResponse
    {
        [JsonPropertyName("current")]
        public CurrentWeather? Current { get; set; }
    }

    private class CurrentWeather
    {
        [JsonPropertyName("time")]
        public string Time { get; set; } = string.Empty;

        [JsonPropertyName("temperature_2m")]
        public double Temperature { get; set; }

        [JsonPropertyName("relative_humidity_2m")]
        public double Humidity { get; set; }

        [JsonPropertyName("precipitation")]
        public double Precipitation { get; set; }

        [JsonPropertyName("weather_code")]
        public int WeatherCode { get; set; }

        [JsonPropertyName("wind_speed_10m")]
        public double WindSpeed { get; set; }
    }
}
