using Microsoft.Extensions.Logging;
using NodaTime;
using PowerScheduler.Application.Features.Factors.Interfaces;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Factors.BuiltIn;

public sealed class WeatherFactor : IScheduleFactor
{
    public const string FactorKey = "weather";
    public const double ComfortTemperatureCelsius = 20.0;
    public const double ExtremeDeviationCelsius = 25.0;
    public const double NeutralTolerance = 0.5;

    private static readonly Duration MaxForecastDistance = Duration.FromHours(3);

    private readonly IWeatherProvider _weatherProvider;
    private readonly ILogger<WeatherFactor> _logger;

    public WeatherFactor(IWeatherProvider weatherProvider, ILogger<WeatherFactor> logger)
    {
        _weatherProvider = weatherProvider;
        _logger = logger;
    }

    public string Key => FactorKey;

    public static readonly IReadOnlyDictionary<string, string> Names = new Dictionary<string, string>
    {
        [PluginLanguages.Ukrainian] = "Погода",
        [PluginLanguages.English] = "Weather"
    };

    public IReadOnlyDictionary<string, string> DisplayNames => Names;

    public double DefaultWeight => 0.4;

    public async Task<FactorResult> EvaluateAsync(FactorContext context, CancellationToken cancellationToken)
    {
        var forecasts = await LoadForecastsAsync(context, cancellationToken);
        var comfort = context.Settings.GetNumber(WeatherSettings.ComfortKey) ?? ComfortTemperatureCelsius;
        var extreme = context.Settings.GetNumber(WeatherSettings.DeviationKey) ?? ExtremeDeviationCelsius;

        return new FactorResult
        {
            FactorKey = Key,
            Scores = context.Slots
                .Select(slot => new SlotScore
                {
                    SlotIndex = slot.Index,
                    Tolerance = ScoreSlot(slot, forecasts, comfort, extreme)
                })
                .ToList()
        };
    }

    public static double ToleranceForTemperature(double temperatureCelsius) =>
        ToleranceForTemperature(temperatureCelsius, ComfortTemperatureCelsius, ExtremeDeviationCelsius);

    public static double ToleranceForTemperature(double temperatureCelsius, double comfortCelsius, double extremeDeviationCelsius)
    {
        var deviation = Math.Abs(temperatureCelsius - comfortCelsius);
        return 1.0 - Math.Clamp(deviation / Math.Max(extremeDeviationCelsius, 1.0), 0.0, 1.0);
    }

    private async Task<IReadOnlyList<WeatherForecast>> LoadForecastsAsync(
        FactorContext context,
        CancellationToken cancellationToken)
    {
        try
        {
            return await _weatherProvider.GetForecastAsync(context.RegionCode, context.Period, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException
                                       && !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Weather forecast for region {RegionCode} is unavailable", context.RegionCode);
            return [];
        }
    }

    private static double ScoreSlot(SlotDescriptor slot, IReadOnlyList<WeatherForecast> forecasts, double comfort, double extreme)
    {
        if (forecasts.Count == 0)
        {
            return NeutralTolerance;
        }

        var midpoint = SlotTime.Midpoint(slot.Interval);
        var nearest = forecasts.MinBy(f => SlotTime.Distance(f.Time, midpoint));

        return nearest is not null && SlotTime.Distance(nearest.Time, midpoint) <= MaxForecastDistance
            ? ToleranceForTemperature(nearest.TemperatureCelsius, comfort, extreme)
            : NeutralTolerance;
    }
}
