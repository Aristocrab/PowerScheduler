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
        ScheduleCalculationJob.Create(Guid.NewGuid(), Duration.FromHours(1));

    [Fact]
    public void Create_StartsPendingForARegionWithoutASolverYet()
    {
        var regionId = Guid.NewGuid();

        var job = ScheduleCalculationJob.Create(regionId, Duration.FromMinutes(30));

        job.Status.ShouldBe(CalculationStatus.Pending);
        job.RegionId.ShouldBe(regionId);
        job.SolverKey.ShouldBeEmpty();
        job.SlotLength.ShouldBe(Duration.FromMinutes(30));
        job.StartedAt.ShouldBeNull();
        job.FinishedAt.ShouldBeNull();
        job.Warnings.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(false, 3600)]
    [InlineData(true, 0)]
    [InlineData(true, -60)]
    public void Create_RejectsInvalidInput(bool hasRegion, int slotSeconds)
    {
        var regionId = hasRegion ? Guid.NewGuid() : Guid.Empty;

        Should.Throw<DomainException>(() => ScheduleCalculationJob.Create(regionId, Duration.FromSeconds(slotSeconds)));
    }

    [Fact]
    public void Start_RecordsTheActiveSolverAndMovesToRunning()
    {
        var job = NewJob();

        job.Start("weighted-greedy", Now);

        job.Status.ShouldBe(CalculationStatus.Running);
        job.SolverKey.ShouldBe("weighted-greedy");
        job.StartedAt.ShouldBe(Now);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Start_RequiresASolverKey(string key)
    {
        Should.Throw<DomainException>(() => NewJob().Start(key, Now));
    }

    [Fact]
    public void Start_OnlyWorksOnPendingJobs()
    {
        var job = NewJob();
        job.Start("weighted-greedy", Now);

        var error = Should.Throw<DomainException>(() => job.Start("weighted-greedy", Now));

        error.Kind.ShouldBe(DomainErrorKind.Conflict);
    }

    [Fact]
    public void Complete_StoresResultAndWarnings()
    {
        var job = NewJob();
        job.Start("weighted-greedy", Now);

        job.Complete(7, ["short", "short too"], Now + Duration.FromSeconds(5));

        job.Status.ShouldBe(CalculationStatus.Succeeded);
        job.ResultSlotCount.ShouldBe(7);
        job.Warnings.ShouldBe(["short", "short too"]);
        job.FinishedAt.ShouldBe(Now + Duration.FromSeconds(5));
    }

    [Fact]
    public void Complete_RequiresRunningJobAndNonNegativeCount()
    {
        var pending = NewJob();
        Should.Throw<DomainException>(() => pending.Complete(1, [], Now));

        var running = NewJob();
        running.Start("weighted-greedy", Now);
        Should.Throw<DomainException>(() => running.Complete(-1, [], Now));
    }

    [Fact]
    public void Fail_RecordsTheErrorAndFinishes()
    {
        var job = NewJob();
        job.Start("weighted-greedy", Now);

        job.Fail("  Algorithm is unavailable.  ", Now + Duration.FromSeconds(1));

        job.Status.ShouldBe(CalculationStatus.Failed);
        job.Error.ShouldBe("Algorithm is unavailable.");
        job.FinishedAt.ShouldBe(Now + Duration.FromSeconds(1));
    }

    [Fact]
    public void Fail_UsesAGenericMessageAndTruncatesLongOnes()
    {
        var blank = NewJob();
        blank.Fail(" ", Now);
        blank.Error.ShouldBe("Calculation failed.");

        var long_ = NewJob();
        long_.Fail(new string('x', ScheduleCalculationJob.ErrorMaxLength + 50), Now);
        long_.Error!.Length.ShouldBe(ScheduleCalculationJob.ErrorMaxLength);
    }

    [Fact]
    public void Fail_CannotFollowAFinishedRun()
    {
        var job = NewJob();
        job.Start("weighted-greedy", Now);
        job.Complete(0, [], Now);

        Should.Throw<DomainException>(() => job.Fail("late", Now));
    }
}
