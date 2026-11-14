namespace PowerScheduler.Application.Features.Factors;

public sealed class WeatherOptions
{
    public const string SectionName = "Weather";

    public string BaseUrl { get; init; } = "https://api.open-meteo.com/";

    public Dictionary<string, WeatherLocation> Locations { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class WeatherLocation
{
    public double Latitude { get; init; }

    public double Longitude { get; init; }
}
