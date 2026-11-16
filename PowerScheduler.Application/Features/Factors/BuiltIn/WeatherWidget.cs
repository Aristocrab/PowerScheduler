using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NodaTime;
using PowerScheduler.Application.Features.Factors.Interfaces;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Factors.BuiltIn;

/// <summary>
/// The weather in Ukraine right now as one value, in the row of key figures: the average temperature over the regions,
/// and how it feels.
/// </summary>
public sealed class WeatherWidget : IDashboardWidget
{
    public const string WidgetKey = "weather-ukraine";

    private static readonly Duration MaxForecastDistance = Duration.FromHours(3);

    private readonly IServiceScopeFactory _scopes;

    public WeatherWidget(IServiceScopeFactory scopes)
    {
        _scopes = scopes;
    }

    public string Key => WidgetKey;

    public IReadOnlyDictionary<string, string> DisplayNames { get; } = new Dictionary<string, string>
    {
        [PluginLanguages.Ukrainian] = "Погода в Україні",
        [PluginLanguages.English] = "Weather in Ukraine"
    };

    public WidgetSize Size => WidgetSize.Small;

    public async Task<WidgetContent> BuildAsync(WidgetContext context, CancellationToken cancellationToken)
    {
        var english = context.Language == PluginLanguages.English;

        // The provider keeps its answers for half an hour, so this is a handful of real requests at most.
        using var scope = _scopes.CreateScope();
        var provider = scope.ServiceProvider.GetRequiredService<IWeatherProvider>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger($"Plugin.{WidgetKey}");
        var period = new Interval(context.Now, context.Now + Duration.FromHours(3));

        var readings = (await Task.WhenAll(context.Regions.Select(region => ReadAsync(provider, logger, region, period, context.Now, cancellationToken))))
            .OfType<WeatherForecast>()
            .ToList();

        if (readings.Count == 0)
        {
            return new TextWidgetContent
            {
                Text = english ? "No forecast is available right now." : "Прогноз зараз недоступний."
            };
        }

        var feels = readings.Where(reading => reading.ApparentTemperatureCelsius is not null).Select(reading => reading.ApparentTemperatureCelsius ?? 0).ToList();

        return new StatWidgetContent
        {
            Label = english ? "Weather in Ukraine" : "Погода в Україні",
            Value = Format(readings.Average(reading => reading.TemperatureCelsius)),
            Hint = feels.Count == 0 ? null : (english ? "Feels like " : "Відчувається як ") + Format(feels.Average())
        };
    }

    private static string Format(double celsius) =>
        Math.Round(celsius).ToString("+0;-0;0", CultureInfo.InvariantCulture) + " °C";

    private static async Task<WeatherForecast?> ReadAsync(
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
            return nearest is not null && SlotTime.Distance(nearest.Time, now) <= MaxForecastDistance ? nearest : null;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException
                                              && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Weather for region {RegionCode} is unavailable", region.Code);
            return null;
        }
    }
}
