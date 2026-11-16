using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NodaTime;
using PowerScheduler.Application.Features.Factors.Interfaces;
using PowerScheduler.Application.Features.Plugins;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Factors.BuiltIn;

/// <summary>
/// The regions where the weather matters most right now: the ones whose temperature is furthest from the comfortable
/// one (the same distance the weather factor works with).
/// </summary>
public sealed class WeatherWidget : IDashboardWidget
{
    public const string WidgetKey = "weather-by-region";

    private static readonly Duration MaxForecastDistance = Duration.FromHours(3);

    private readonly IServiceScopeFactory _scopes;

    public WeatherWidget(IServiceScopeFactory scopes)
    {
        _scopes = scopes;
    }

    public string Key => WidgetKey;

    public IReadOnlyDictionary<string, string> DisplayNames { get; } = new Dictionary<string, string>
    {
        [PluginLanguages.Ukrainian] = "Погода по регіонах",
        [PluginLanguages.English] = "Weather by region"
    };

    public WidgetSize Size => WidgetSize.Half;

    public async Task<WidgetContent> BuildAsync(WidgetContext context, CancellationToken cancellationToken)
    {
        var english = context.Language == PluginLanguages.English;
        var comfort = context.Settings.GetNumber(WeatherSettings.ComfortKey) ?? WeatherFactor.ComfortTemperatureCelsius;
        var rows = (int)Math.Clamp(context.Settings.GetNumber(WeatherSettings.RowsKey) ?? 5, 1, 10);

        // The provider keeps its answers for half an hour, so this is a handful of real requests at most.
        using var scope = _scopes.CreateScope();
        var provider = scope.ServiceProvider.GetRequiredService<IWeatherProvider>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger($"Plugin.{WidgetKey}");
        var period = new Interval(context.Now, context.Now + Duration.FromHours(3));

        var readings = await Task.WhenAll(context.Regions.Select(region => ReadAsync(provider, logger, region, period, context.Now, cancellationToken)));
        var known = readings.OfType<(RegionSnapshot Region, double Temperature)>().ToList();

        if (known.Count == 0)
        {
            return new TextWidgetContent
            {
                Text = english ? "No forecast is available right now." : "Прогноз зараз недоступний."
            };
        }

        var table = known
            .OrderByDescending(reading => Math.Abs(reading.Temperature - comfort))
            .ThenBy(reading => reading.Region.Name, StringComparer.Ordinal)
            .Take(rows)
            .Select(reading => (IReadOnlyList<string>)
            [
                english ? reading.Region.NameEnglish ?? reading.Region.Name : reading.Region.Name,
                reading.Temperature.ToString("+0.#;-0.#;0", CultureInfo.InvariantCulture) + " °C"
            ])
            .ToList();

        return new TableWidgetContent
        {
            Columns = english ? ["Region", "Now"] : ["Регіон", "Зараз"],
            Rows = table
        };
    }

    private static async Task<(RegionSnapshot Region, double Temperature)?> ReadAsync(
        IWeatherProvider provider,
        ILogger logger,
        RegionSnapshot region,
        Interval period,
        Instant now,
        CancellationToken cancellationToken)
    {
        try
        {
            var forecasts = await provider.GetForecastAsync(region.Code, period, cancellationToken);
            var nearest = forecasts.MinBy(forecast => SlotTime.Distance(forecast.Time, now));
            return nearest is not null && SlotTime.Distance(nearest.Time, now) <= MaxForecastDistance
                ? (region, nearest.TemperatureCelsius)
                : null;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException
                                              && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Weather for region {RegionCode} is unavailable", region.Code);
            return null;
        }
    }
}
