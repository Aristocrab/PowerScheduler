using Microsoft.Extensions.Caching.Memory;
using NodaTime;
using NodaTime.Text;
using PowerScheduler.Application.Features.Factors.Interfaces;

namespace PowerScheduler.Application.Features.Factors.Services;

/// <summary>
/// Remembers forecasts for a while. Every generation run asks for the same days of the same regions (and
/// every change trigger starts a run for all regions), while the forecast itself changes slowly. Only
/// successful answers are kept, so a failing service is asked again on the next run.
/// </summary>
public sealed class CachingWeatherProvider : IWeatherProvider
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

    private readonly IWeatherProvider _inner;
    private readonly IMemoryCache _cache;

    public CachingWeatherProvider(IWeatherProvider inner, IMemoryCache cache)
    {
        _inner = inner;
        _cache = cache;
    }

    public async Task<IReadOnlyList<WeatherForecast>> GetForecastAsync(
        string regionCode,
        Interval period,
        CancellationToken cancellationToken)
    {
        // The provider fetches whole UTC days, so the key is the days, not the exact minute of the request.
        var startDate = period.Start.InUtc().Date;
        var endDate = (period.End - Duration.Epsilon).InUtc().Date;
        var key = $"weather|{regionCode}|{LocalDatePattern.Iso.Format(startDate)}|{LocalDatePattern.Iso.Format(endDate)}";

        if (_cache.TryGetValue(key, out IReadOnlyList<WeatherForecast>? cached) && cached is not null)
        {
            return cached;
        }

        var forecasts = await _inner.GetForecastAsync(regionCode, period, cancellationToken);
        _cache.Set(key, forecasts, Lifetime);
        return forecasts;
    }
}
