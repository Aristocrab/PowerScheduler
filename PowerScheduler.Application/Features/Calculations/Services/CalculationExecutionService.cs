using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NodaTime;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Plugins.Services;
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
    private readonly IEnumerable<IScheduleFactor> _factors;
    private readonly IPluginAvailabilityService _availability;
    private readonly ILogger<CalculationExecutionService> _logger;

    public CalculationExecutionService(
        AppDbContext db,
        IClock clock,
        IServiceProvider serviceProvider,
        IEnumerable<IScheduleFactor> factors,
        IPluginAvailabilityService availability,
        ILogger<CalculationExecutionService> logger)
    {
        _db = db;
        _clock = clock;
        _serviceProvider = serviceProvider;
        _factors = factors;
        _availability = availability;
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

        job.Start(_clock.GetCurrentInstant());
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
        var schedule = await _db.Schedules
            .Include(s => s.Slots)
            .Include(s => s.Constraints)
            .FirstOrDefaultAsync(s => s.Id == job.ScheduleId, cancellationToken)
            ?? throw new DomainException("The schedule no longer exists.");

        var region = await _db.Regions
            .Include(r => r.ConsumerQueues)
            .FirstOrDefaultAsync(r => r.Id == schedule.RegionId, cancellationToken)
            ?? throw new DomainException("The region of the schedule no longer exists.");

        if (region.ConsumerQueues.Count == 0)
        {
            throw new DomainException("The region has no consumer queues to schedule.");
        }

        var availability = await _availability.GetAsync(cancellationToken);
        if (availability.DisabledSolverKeys.Contains(job.SolverKey))
        {
            throw new DomainException($"Solver '{job.SolverKey}' belongs to a disabled plugin.");
        }

        var solver = _serviceProvider.GetKeyedService<IScheduleSolver>(job.SolverKey)
            ?? throw new DomainException($"Solver '{job.SolverKey}' is not registered.");

        var slots = CalculationSlotGrid.Build(schedule.StartsAt, schedule.EndsAt, job.SlotLength);
        if (slots.Count > MaxSlots)
        {
            throw new DomainException(
                $"The period contains {slots.Count} slots; at most {MaxSlots} are supported. Use a longer slot length.");
        }

        var warnings = new List<string>();
        var period = new Interval(schedule.StartsAt, schedule.EndsAt);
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
            Period = period,
            Slots = slots,
            Queues = region.ConsumerQueues
                .Select(q => new QueueDescriptor
                {
                    QueueId = q.Id,
                    GridSectorId = q.GridSectorId,
                    Number = q.Number,
                    PriorityLevel = (int)q.Priority,
                    LoadMw = q.LoadMw
                })
                .ToList(),
            Constraints = schedule.Constraints.Select(ToDescriptor).ToList(),
            FactorScores = factorScores,
            OutageSlotsPerQueue = job.OutageSlotsPerQueue,
            MaxConcurrentQueues = job.MaxConcurrentQueues
        };

        var solution = await solver.SolveAsync(problem, cancellationToken);
        warnings.AddRange(solution.Warnings);

        var queuesById = region.ConsumerQueues.ToDictionary(q => q.Id);
        var validIndexes = slots.Select(s => s.Index).ToHashSet();
        foreach (var assignment in solution.Assignments)
        {
            if (!queuesById.ContainsKey(assignment.QueueId) || !validIndexes.Contains(assignment.SlotIndex))
            {
                throw new DomainException($"Solver '{job.SolverKey}' returned an assignment outside the problem.");
            }
        }

        var outages = OutageMerger.Merge(solution.Assignments, slots);

        schedule.ClearSlots();
        foreach (var outage in outages)
        {
            var queue = queuesById[outage.QueueId];
            schedule.AddSlot(queue.Id, queue.GridSectorId, outage.StartsAt, outage.EndsAt, queue.LoadMw);
        }

        warnings.AddRange(schedule.FindViolations().Select(v => $"Constraint violated: {v.Message}"));

        return new Outcome(outages.Count, warnings);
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

        var implementations = _factors
            .GroupBy(f => f.Key)
            .ToDictionary(g => g.Key, g => g.First());

        var context = new FactorContext
        {
            RegionId = region.Id,
            RegionCode = region.Code,
            TimeZone = DateTimeZoneProviders.Tzdb[TimeZoneId],
            Period = period,
            Slots = slots
        };

        var scores = new List<WeightedFactorScores>();
        foreach (var factor in weights.Where(f => !disabledFactorKeys.Contains(f.Key)))
        {
            if (!implementations.TryGetValue(factor.Key, out var implementation))
            {
                warnings.Add($"Factor '{factor.Key}' is not available and was ignored.");
                continue;
            }

            try
            {
                var result = await implementation.EvaluateAsync(context, cancellationToken);
                scores.Add(new WeightedFactorScores
                {
                    FactorKey = factor.Key,
                    Weight = factor.Weight.Value,
                    Scores = result.Scores
                });
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Factor {FactorKey} failed during a calculation", factor.Key);
                warnings.Add($"Factor '{factor.Key}' failed and was ignored.");
            }
        }

        return scores;
    }

    private static ConstraintDescriptor ToDescriptor(ScheduleConstraint constraint) => new()
    {
        Kind = constraint.Kind switch
        {
            ScheduleConstraintKind.MaxOutageDuration => ConstraintKind.MaxOutageDuration,
            ScheduleConstraintKind.MinGapBetweenOutages => ConstraintKind.MinGapBetweenOutages,
            ScheduleConstraintKind.MaxConcurrentLoad => ConstraintKind.MaxConcurrentLoad,
            _ => throw new DomainException("Constraint kind is invalid.")
        },
        QueueId = constraint.QueueId,
        GridSectorId = constraint.GridSectorId,
        Duration = constraint.DurationLimit,
        LoadMw = constraint.LoadLimitMw
    };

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
