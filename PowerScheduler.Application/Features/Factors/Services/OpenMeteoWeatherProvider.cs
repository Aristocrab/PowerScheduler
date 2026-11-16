using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Options;
using NodaTime;
using NodaTime.Text;
using PowerScheduler.Application.Features.Factors.Interfaces;

namespace PowerScheduler.Application.Features.Factors.Services;

public sealed class OpenMeteoWeatherProvider : IWeatherProvider
{
    private static readonly LocalDateTimePattern TimePattern =
        LocalDateTimePattern.CreateWithInvariantCulture("uuuu'-'MM'-'dd'T'HH':'mm");

    private readonly HttpClient _httpClient;
    private readonly WeatherOptions _options;

    public OpenMeteoWeatherProvider(HttpClient httpClient, IOptions<WeatherOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _httpClient.BaseAddress ??= new Uri(_options.BaseUrl);
    }

    public async Task<IReadOnlyList<WeatherForecast>> GetForecastAsync(
        string regionCode,
        Interval period,
        CancellationToken cancellationToken)
    {
        if (!_options.Locations.TryGetValue(regionCode, out var location))
        {
            return [];
        }

        var startDate = period.Start.InUtc().Date;
        var endDate = (period.End - Duration.Epsilon).InUtc().Date;
        var url = string.Create(
            CultureInfo.InvariantCulture,
            $"v1/forecast?latitude={location.Latitude}&longitude={location.Longitude}" +
            $"&hourly=temperature_2m,apparent_temperature&timezone=UTC" +
            $"&start_date={LocalDatePattern.Iso.Format(startDate)}&end_date={LocalDatePattern.Iso.Format(endDate)}");

        using var response = await _httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        return Parse(json);
    }

    public static IReadOnlyList<WeatherForecast> Parse(string json)
    {
        using var document = JsonDocument.Parse(json);

        if (!document.RootElement.TryGetProperty("hourly", out var hourly)
            || !hourly.TryGetProperty("time", out var times)
            || !hourly.TryGetProperty("temperature_2m", out var temperatures))
        {
            return [];
        }

        // Older answers and other services may not have it; then the "feels like" value is simply missing.
        var hasApparent = hourly.TryGetProperty("apparent_temperature", out var apparent) && apparent.ValueKind == JsonValueKind.Array;
        var forecasts = new List<WeatherForecast>();
        var count = Math.Min(times.GetArrayLength(), temperatures.GetArrayLength());

        for (var i = 0; i < count; i++)
        {
            var temperature = temperatures[i];
            var parsedTime = TimePattern.Parse(times[i].GetString() ?? string.Empty);
            if (temperature.ValueKind != JsonValueKind.Number || !parsedTime.Success)
            {
                continue;
            }

            forecasts.Add(new WeatherForecast
            {
                Time = parsedTime.Value.InUtc().ToInstant(),
                TemperatureCelsius = temperature.GetDouble(),
                ApparentTemperatureCelsius = hasApparent && i < apparent.GetArrayLength() && apparent[i].ValueKind == JsonValueKind.Number
                    ? apparent[i].GetDouble()
                    : null
            });
        }

        return forecasts;
    }
}
