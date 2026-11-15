using NodaTime;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Domain.Entities;

/// <summary>
/// One run of the schedule generator for one region. Jobs are created by the system only; the table of
/// jobs is the read-only history of generations.
/// </summary>
public sealed class ScheduleCalculationJob : Entity
{
    public const int SolverKeyMaxLength = 100;
    public const int ErrorMaxLength = 2000;

    private ScheduleCalculationJob()
    {
    }

    public Guid RegionId { get; private set; }

    /// <summary>
    /// The algorithm that was active when the run started; empty while the run is still pending.
    /// </summary>
    public string SolverKey { get; private set; } = string.Empty;

    public Duration SlotLength { get; private set; }

    public CalculationStatus Status { get; private set; }

    public Instant? StartedAt { get; private set; }

    public Instant? FinishedAt { get; private set; }

    public int ResultSlotCount { get; private set; }

    public string? Error { get; private set; }

    public string[] Warnings { get; private set; } = [];

    public static ScheduleCalculationJob Create(Guid regionId, Duration slotLength)
    {
        if (regionId == Guid.Empty)
        {
            throw new DomainException("Region is required.");
        }

        if (slotLength <= Duration.Zero)
        {
            throw new DomainException("Slot length must be positive.");
        }

        return new ScheduleCalculationJob
        {
            RegionId = regionId,
            SlotLength = slotLength,
            Status = CalculationStatus.Pending
        };
    }

    public void Start(string solverKey, Instant now)
    {
        if (Status != CalculationStatus.Pending)
        {
            throw new DomainException("Only a pending calculation can be started.", DomainErrorKind.Conflict);
        }

        if (string.IsNullOrWhiteSpace(solverKey) || solverKey.Length > SolverKeyMaxLength)
        {
            throw new DomainException("Solver key is required.");
        }

        SolverKey = solverKey;
        Status = CalculationStatus.Running;
        StartedAt = now;
    }

    public void Complete(int resultSlotCount, IEnumerable<string> warnings, Instant now)
    {
        if (Status != CalculationStatus.Running)
        {
            throw new DomainException("Only a running calculation can be completed.", DomainErrorKind.Conflict);
        }

        if (resultSlotCount < 0)
        {
            throw new DomainException("Result slot count cannot be negative.");
        }

        Status = CalculationStatus.Succeeded;
        ResultSlotCount = resultSlotCount;
        Warnings = warnings.ToArray();
        FinishedAt = now;
    }

    public void Fail(string error, Instant now)
    {
        if (Status is CalculationStatus.Succeeded or CalculationStatus.Failed)
        {
            throw new DomainException("A finished calculation cannot fail.", DomainErrorKind.Conflict);
        }

        var message = string.IsNullOrWhiteSpace(error) ? "Calculation failed." : error.Trim();
        Error = message.Length > ErrorMaxLength ? message[..ErrorMaxLength] : message;
        Status = CalculationStatus.Failed;
        FinishedAt = now;
    }
}
