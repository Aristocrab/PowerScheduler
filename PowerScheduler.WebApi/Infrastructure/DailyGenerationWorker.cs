using NodaTime;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Calculations.Services;
using PowerScheduler.Application.Features.Generation.Services;
using PowerScheduler.Application.Features.Settings;

namespace PowerScheduler.WebApi.Infrastructure;

/// <summary>
/// Keeps every region that has a capacity supplied with schedules for today and tomorrow: it requests a
/// generation on startup and once a day at the time configured in the settings (Kyiv time).
/// </summary>
public sealed class DailyGenerationWorker : BackgroundService
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(30);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IClock _clock;
    private readonly ILogger<DailyGenerationWorker> _logger;

    public DailyGenerationWorker(
        IServiceScopeFactory scopeFactory,
        IClock clock,
        ILogger<DailyGenerationWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _clock = clock;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var zone = DateTimeZoneProviders.Tzdb[CalculationExecutionService.TimeZoneId];
        LocalDate? lastDailyRun = null;

        try
        {
            // A restart must not leave a region without today's and tomorrow's schedule.
            await RequestAsync(stoppingToken);
            var startup = _clock.GetCurrentInstant().InZone(zone);
            if (startup.TimeOfDay >= await ReadDailyTimeAsync(stoppingToken))
            {
                lastDailyRun = startup.Date;
            }

            using var timer = new PeriodicTimer(CheckInterval);
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                var now = _clock.GetCurrentInstant().InZone(zone);
                if (lastDailyRun != now.Date && now.TimeOfDay >= await ReadDailyTimeAsync(stoppingToken))
                {
                    await RequestAsync(stoppingToken);
                    lastDailyRun = now.Date;
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Shutting down.
        }
    }

    private async Task<LocalTime> ReadDailyTimeAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return (await db.GetSettingsAsync(cancellationToken)).DailyGenerationTime;
    }

    private async Task RequestAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var generation = scope.ServiceProvider.GetRequiredService<IScheduleGenerationService>();
            await generation.RequestAutomaticAsync(null, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Requesting the daily schedule generation failed");
        }
    }
}
