using NodaTime;
using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.Domain.Enums;
using Shouldly;

namespace PowerScheduler.Tests.Domain;

public sealed class ScheduleCalculationJobTests
{
    private static readonly Instant Now = Instant.FromUtc(2026, 3, 1, 12, 0);

    private static ScheduleCalculationJob NewJob() =>
        ScheduleCalculationJob.Create(Guid.NewGuid(), "weighted-greedy", Duration.FromHours(1), 2, 3);

    [Fact]
    public void Create_StartsPendingWithParameters()
    {
        var scheduleId = Guid.NewGuid();

        var job = ScheduleCalculationJob.Create(scheduleId, "round-robin-fairness", Duration.FromMinutes(30), 4, 2);

        job.Status.ShouldBe(CalculationStatus.Pending);
        job.ScheduleId.ShouldBe(scheduleId);
        job.SolverKey.ShouldBe("round-robin-fairness");
        job.SlotLength.ShouldBe(Duration.FromMinutes(30));
        job.OutageSlotsPerQueue.ShouldBe(4);
        job.MaxConcurrentQueues.ShouldBe(2);
        job.StartedAt.ShouldBeNull();
        job.FinishedAt.ShouldBeNull();
        job.Warnings.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(false, "weighted-greedy", 3600, 1, 1)]
    [InlineData(true, "", 3600, 1, 1)]
    [InlineData(true, "   ", 3600, 1, 1)]
    [InlineData(true, "weighted-greedy", 0, 1, 1)]
    [InlineData(true, "weighted-greedy", -60, 1, 1)]
    [InlineData(true, "weighted-greedy", 3600, 0, 1)]
    [InlineData(true, "weighted-greedy", 3600, 1, 0)]
    public void Create_RejectsInvalidInput(bool hasSchedule, string key, int slotSeconds, int perQueue, int concurrent)
    {
        var scheduleId = hasSchedule ? Guid.NewGuid() : Guid.Empty;

        Should.Throw<DomainException>(() => ScheduleCalculationJob.Create(
            scheduleId,
            key,
            Duration.FromSeconds(slotSeconds),
            perQueue,
            concurrent));
    }

    [Fact]
    public void Lifecycle_PendingToRunningToSucceeded()
    {
        var job = NewJob();

        job.Start(Now);
        job.Status.ShouldBe(CalculationStatus.Running);
        job.StartedAt.ShouldBe(Now);

        job.Complete(5, ["one", "two"], Now + Duration.FromSeconds(3));

        job.Status.ShouldBe(CalculationStatus.Succeeded);
        job.ResultSlotCount.ShouldBe(5);
        job.Warnings.ShouldBe(["one", "two"]);
        job.FinishedAt.ShouldBe(Now + Duration.FromSeconds(3));
        job.Error.ShouldBeNull();
    }

    [Fact]
    public void Start_RequiresPending()
    {
        var job = NewJob();
        job.Start(Now);

        var exception = Should.Throw<DomainException>(() => job.Start(Now));

        exception.Kind.ShouldBe(DomainErrorKind.Conflict);
    }

    [Fact]
    public void Complete_RequiresRunning()
    {
        var job = NewJob();

        Should.Throw<DomainException>(() => job.Complete(1, [], Now))
            .Kind.ShouldBe(DomainErrorKind.Conflict);
    }

    [Fact]
    public void Complete_RejectsNegativeSlotCount()
    {
        var job = NewJob();
        job.Start(Now);

        Should.Throw<DomainException>(() => job.Complete(-1, [], Now));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Fail_WorksFromPendingAndRunning(bool started)
    {
        var job = NewJob();
        if (started)
        {
            job.Start(Now);
        }

        job.Fail("  boom  ", Now);

        job.Status.ShouldBe(CalculationStatus.Failed);
        job.Error.ShouldBe("boom");
        job.FinishedAt.ShouldBe(Now);
    }

    [Fact]
    public void Fail_TruncatesLongErrorsAndDefaultsEmptyOnes()
    {
        var long_ = NewJob();
        long_.Fail(new string('x', ScheduleCalculationJob.ErrorMaxLength + 50), Now);
        long_.Error!.Length.ShouldBe(ScheduleCalculationJob.ErrorMaxLength);

        var empty = NewJob();
        empty.Fail(" ", Now);
        empty.Error.ShouldBe("Calculation failed.");
    }

    [Fact]
    public void Fail_IsRejectedOnFinishedJobs()
    {
        var succeeded = NewJob();
        succeeded.Start(Now);
        succeeded.Complete(0, [], Now);

        var failed = NewJob();
        failed.Fail("x", Now);

        Should.Throw<DomainException>(() => succeeded.Fail("late", Now)).Kind.ShouldBe(DomainErrorKind.Conflict);
        Should.Throw<DomainException>(() => failed.Fail("again", Now)).Kind.ShouldBe(DomainErrorKind.Conflict);
    }
}
