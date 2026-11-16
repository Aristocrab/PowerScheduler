using System.Globalization;
using PowerScheduler.Application.Features.Plugins;
using PowerScheduler.Application.Features.Plugins.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NodaTime;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Plugins.Services;
using PowerScheduler.Application.Features.Settings;
using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.Domain.Enums;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Calculations.Services;

public sealed class CalculationExecutionService : ICalculationExecutionService
{
    public const string TimeZoneId = "Europe/Kyiv";
    public const int MaxSlots = 5000;
    public const int MaxWarnings = 100;

    private readonly AppDbContext _db;
    private readonly IClock _clock;
    private readonly IServiceProvider _serviceProvider;
    private readonly IEnumerable<IScheduleFactor> _builtInFactors;
    private readonly IPluginRegistry _pluginRegistry;
    private readonly IHttpClientFactory _httpClients;
    private readonly ILoggerFactory _loggerFactory;
    private readonly IPluginAvailabilityService _availability;
    private readonly IPluginSettingsService _pluginSettings;
    private readonly ILogger<CalculationExecutionService> _logger;

    public CalculationExecutionService(
        AppDbContext db,
        IClock clock,
        IServiceProvider serviceProvider,
        IEnumerable<IScheduleFactor> factors,
        IPluginRegistry pluginRegistry,
        IHttpClientFactory httpClients,
        ILoggerFactory loggerFactory,
        IPluginAvailabilityService availability,
        IPluginSettingsService pluginSettings,
        ILogger<CalculationExecutionService> logger)
    {
        _db = db;
        _clock = clock;
        _serviceProvider = serviceProvider;
        _builtInFactors = factors;
        _pluginRegistry = pluginRegistry;
        _httpClients = httpClients;
        _loggerFactory = loggerFactory;
        _availability = availability;
        _pluginSettings = pluginSettings;
        _logger = logger;
    }

    public async Task<IReadOnlyList<Guid>> RecoverAsync(CancellationToken cancellationToken)
    {
        var interrupted = await _db.ScheduleCalculationJobs
            .Where(j => j.Status == CalculationStatus.Running)
            .ToListAsync(cancellationToken);

        if (interrupted.Count > 0)
        {
            var now = _clock.GetCurrentInstant();
            foreach (var job in interrupted)
            {
                job.Fail("Interrupted by an application restart.", now);
            }

            await _db.SaveChangesAsync(cancellationToken);
        }

        return await _db.ScheduleCalculationJobs
            .AsNoTracking()
            .Where(j => j.Status == CalculationStatus.Pending)
            .OrderBy(j => j.CreatedAt)
            .Select(j => j.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task ExecuteAsync(Guid jobId, CancellationToken cancellationToken)
    {
        var job = await _db.ScheduleCalculationJobs.FirstOrDefaultAsync(j => j.Id == jobId, cancellationToken);
        if (job is null || job.Status != CalculationStatus.Pending)
        {
            return;
        }

        var settings = await _db.GetSettingsAsync(cancellationToken);
        job.Start(settings.ActiveSolverKey, _clock.GetCurrentInstant());
        await _db.SaveChangesAsync(cancellationToken);

        try
        {
            var outcome = await RunAsync(job, cancellationToken);
            job.Complete(outcome.SlotCount, outcome.Warnings.Take(MaxWarnings), _clock.GetCurrentInstant());
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The job stays Running; RecoverAsync marks it failed on the next start.
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Calculation {JobId} failed", jobId);

            _db.ChangeTracker.Clear();
            var failed = await _db.ScheduleCalculationJobs.FirstAsync(j => j.Id == jobId, CancellationToken.None);
            failed.Fail(
                ex is DomainException ? ex.Message : "Calculation failed unexpectedly.",
                _clock.GetCurrentInstant());
            await _db.SaveChangesAsync(CancellationToken.None);
        }
    }

    private async Task<Outcome> RunAsync(ScheduleCalculationJob job, CancellationToken cancellationToken)
    {
        var region = await _db.Regions
            .Include(r => r.ConsumerQueues)
            .FirstOrDefaultAsync(r => r.Id == job.RegionId, cancellationToken)
            ?? throw new DomainException("The region no longer exists.");

        if (region.CapacityMw is not { } capacity)
        {
            throw new DomainException("The region has no capacity set.");
        }

        var availability = await _availability.GetAsync(cancellationToken);
        if (availability.DisabledSolverKeys.Contains(job.SolverKey))
        {
            throw new DomainException($"Algorithm '{job.SolverKey}' is unavailable: its plugin is disabled.");
        }

        var solver = _serviceProvider.GetKeyedService<IScheduleSolver>(job.SolverKey)
            ?? _pluginRegistry.Solvers.FirstOrDefault(candidate => candidate.Key == job.SolverKey)
            ?? throw new DomainException($"Algorithm '{job.SolverKey}' is unavailable: it is not registered.");

        var zone = DateTimeZoneProviders.Tzdb[TimeZoneId];
        // The plan starts at the current minute: what happened before it stays, what is running is cut here.
        var clockNow = _clock.GetCurrentInstant();
        var now = Instant.FromUnixTimeTicks(clockNow.ToUnixTimeTicks() - clockNow.ToUnixTimeTicks() % NodaConstants.TicksPerMinute);
        var today = now.InZone(zone).Date;
        var settings = await _db.GetSettingsAsync(cancellationToken);
        var days = Enumerable.Range(0, settings.HorizonDays)
            .Select(offset => today.PlusDays(offset))
            .Select(date => new DayRange(
                date,
                date.AtStartOfDayInZone(zone).ToInstant(),
                date.PlusDays(1).AtStartOfDayInZone(zone).ToInstant()))
            .ToList();

        var dayStarts = days.Select(d => d.Start).ToList();
        var schedules = await _db.Schedules
            .Include(s => s.Slots)
            .Where(s => s.RegionId == region.Id && dayStarts.Contains(s.StartsAt))
            .ToListAsync(cancellationToken);

        // Days beyond the horizon (left from a longer horizon or another algorithm) lose their outages that
        // have not started, so they cannot contradict the new plan.
        var horizonEnd = days[^1].End;
        var beyondHorizon = await _db.Schedules
            .Include(s => s.Slots)
            .Where(s => s.RegionId == region.Id && s.StartsAt >= horizonEnd)
            .ToListAsync(cancellationToken);

        // Every slot that has not ended yet is planned, the running one as a whole; the result is cut at "now".
        var slots = new List<SlotDescriptor>();
        foreach (var day in days)
        {
            foreach (var slot in CalculationSlotGrid.Build(day.Start, day.End, job.SlotLength))
            {
                if (slot.Interval.End > now)
                {
                    slots.Add(new SlotDescriptor { Index = slots.Count, Interval = slot.Interval });
                }
            }
        }

        if (slots.Count == 0 || slots.Count > MaxSlots)
        {
            throw new DomainException($"The planning horizon contains {slots.Count} slots, which is not supported.");
        }

        var cutoff = now;
        var warnings = new List<string>();
        var queues = region.ConsumerQueues.ToList();
        var queuesById = queues.ToDictionary(q => q.Id);
        if (queues.Count == 0)
        {
            warnings.Add("The region has no consumer queues, so no outages are planned.");
        }

        var required = Math.Max(0m, queues.Sum(q => q.LoadMw) - capacity);
        var merged = new List<MergedOutage>();
        // The algorithm always runs (even without a deficit): a custom one may decide on its own, for example by region.
        if (queues.Count > 0)
        {
            var period = new Interval(slots[0].Interval.Start, slots[^1].Interval.End);
            var factorScores = await EvaluateFactorsAsync(
                region,
                period,
                slots,
                availability.DisabledFactorKeys,
                warnings,
                cancellationToken);

            var problem = new SchedulingProblem
            {
                RegionId = region.Id,
                RegionCode = region.Code,
                RegionName = region.Name,
                TimeZone = zone,
                CapacityMw = capacity,
                TotalLoadMw = queues.Sum(q => q.LoadMw),
                Period = period,
                Slots = slots,
                Queues = queues
                    .Select(q => new QueueDescriptor
                    {
                        QueueId = q.Id,
                        GridSectorId = q.GridSectorId,
                        Number = q.Number,
                        PriorityLevel = (int)q.Priority,
                        LoadMw = q.LoadMw
                    })
                    .ToList(),
                Constraints = [],
                FactorScores = factorScores,
                RequiredOutageLoadMw = required,
                AllowCriticalCuts = settings.AllowCriticalCuts,
                Settings = await _pluginSettings.GetValuesForSolverAsync(job.SolverKey, cancellationToken)
            };

            var solution = await solver.SolveAsync(problem, cancellationToken);
            warnings.AddRange(solution.Warnings);

            var validIndexes = slots.Select(s => s.Index).ToHashSet();
            foreach (var assignment in solution.Assignments)
            {
                if (!queuesById.ContainsKey(assignment.QueueId) || !validIndexes.Contains(assignment.SlotIndex))
                {
                    throw new DomainException($"Algorithm '{job.SolverKey}' returned an assignment outside the problem.");
                }
            }

            merged.AddRange(OutageMerger.Merge(solution.Assignments, slots));
        }

        var planned = 0;
        foreach (var day in days)
        {
            var schedule = schedules.FirstOrDefault(s => s.StartsAt == day.Start);
            if (schedule is null)
            {
                schedule = Schedule.CreatePublished(
                    region.Id,
                    string.Create(CultureInfo.InvariantCulture, $"{region.Name} {day.Date:yyyy-MM-dd}"),
                    day.Start,
                    day.End,
                    now);
                _db.Schedules.Add(schedule);
            }

            var outages = new List<PlannedOutage>();
            foreach (var outage in merged)
            {
                var startsAt = Instant.Max(Instant.Max(outage.StartsAt, day.Start), cutoff);
                var endsAt = Instant.Min(outage.EndsAt, day.End);

                if (startsAt >= endsAt)
                {
                    continue;
                }

                var queue = queuesById[outage.QueueId];
                outages.Add(new PlannedOutage(queue.Id, queue.GridSectorId, startsAt, endsAt, queue.LoadMw));
            }

            schedule.RebuildFrom(cutoff, outages);
            planned += outages.Count;
        }

        foreach (var schedule in beyondHorizon)
        {
            schedule.RebuildFrom(cutoff, []);
        }

        return new Outcome(planned, warnings);
    }

    private async Task<IReadOnlyList<WeightedFactorScores>> EvaluateFactorsAsync(
        Region region,
        Interval period,
        IReadOnlyList<SlotDescriptor> slots,
        IReadOnlySet<string> disabledFactorKeys,
        List<string> warnings,
        CancellationToken cancellationToken)
    {
        var weights = await _db.Factors
            .AsNoTracking()
            .Where(f => f.Weight.Enabled && f.Weight.Value > 0)
            .ToListAsync(cancellationToken);

        var implementations = _builtInFactors.Concat(_pluginRegistry.Factors)
            .GroupBy(f => f.Key)
            .ToDictionary(g => g.Key, g => g.First());

        // Factors do not depend on each other and some wait for a web service, so they run side by side.
        // Results are collected in the order of the weights, so scores and warnings stay deterministic.
        var zone = DateTimeZoneProviders.Tzdb[TimeZoneId];
        // The settings are read one after another first: the factors below run side by side, the database context does not.
        var active = weights.Where(f => !disabledFactorKeys.Contains(f.Key)).ToList();
        var settingsByFactor = new Dictionary<string, PluginSettings>();
        foreach (var factor in active)
        {
            settingsByFactor[factor.Key] = await _pluginSettings.GetValuesForFactorAsync(factor.Key, cancellationToken);
        }

        var evaluations = active
            .Select(factor => EvaluateFactorAsync(factor, implementations, settingsByFactor[factor.Key], region, zone, period, slots, cancellationToken))
            .ToList();
        var results = await Task.WhenAll(evaluations);

        var scores = new List<WeightedFactorScores>();
        foreach (var (score, warning) in results)
        {
            if (score is not null)
            {
                scores.Add(score);
            }

            if (warning is not null)
            {
                warnings.Add(warning);
            }
        }

        return scores;
    }

    private async Task<(WeightedFactorScores? Scores, string? Warning)> EvaluateFactorAsync(
        Factor factor,
        IReadOnlyDictionary<string, IScheduleFactor> implementations,
        PluginSettings pluginSettings,
        Region region,
        DateTimeZone zone,
        Interval period,
        IReadOnlyList<SlotDescriptor> slots,
        CancellationToken cancellationToken)
    {
        if (!implementations.TryGetValue(factor.Key, out var implementation))
        {
            return (null, $"Factor '{factor.Key}' is not available and was ignored.");
        }

        // Every factor gets its own logger (category Plugin.<key>) and the guarded HTTP client for plugins.
        var context = new FactorContext
        {
            RegionId = region.Id,
            RegionCode = region.Code,
            TimeZone = zone,
            Period = period,
            Slots = slots,
            Logger = _loggerFactory.CreateLogger($"Plugin.{factor.Key}"),
            Http = _httpClients.CreateClient(PluginHttp.ClientName),
            Settings = pluginSettings
        };

        try
        {
            var result = await implementation.EvaluateAsync(context, cancellationToken);
            return (new WeightedFactorScores
            {
                FactorKey = factor.Key,
                Weight = factor.Weight.Value,
                Scores = result.Scores
            }, null);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Factor {FactorKey} failed during a calculation", factor.Key);
            return (null, $"Factor '{factor.Key}' failed and was ignored.");
        }
    }

    private sealed class DayRange
    {
        public DayRange(LocalDate date, Instant start, Instant end)
        {
            Date = date;
            Start = start;
            End = end;
        }

        public LocalDate Date { get; }

        public Instant Start { get; }

        public Instant End { get; }
    }

    private sealed class Outcome
    {
        public Outcome(int slotCount, IReadOnlyList<string> warnings)
        {
            SlotCount = slotCount;
            Warnings = warnings;
        }

        public int SlotCount { get; }

        public IReadOnlyList<string> Warnings { get; }
    }
}
