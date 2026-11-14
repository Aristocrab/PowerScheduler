using NodaTime;

namespace PowerScheduler.Application.Features.Factors.Interfaces;

public interface IWeatherProvider
{
    Task<IReadOnlyList<WeatherForecast>> GetForecastAsync(
        string regionCode,
        Interval period,
        CancellationToken cancellationToken);
}

public sealed class WeatherForecast
{
    public required Instant Time { get; init; }

    public required double TemperatureCelsius { get; init; }
}
