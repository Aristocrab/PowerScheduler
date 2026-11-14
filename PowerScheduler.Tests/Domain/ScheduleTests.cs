using NodaTime;
using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.Domain.Enums;
using Shouldly;

namespace PowerScheduler.Tests.Domain;

public sealed class ScheduleTests
{
    private static readonly Instant Day = Instant.FromUtc(2026, 3, 1, 0, 0);
    private static readonly Instant Now = Instant.FromUtc(2026, 2, 28, 12, 0);

    private readonly Guid _sectorId = Guid.NewGuid();

    private static Instant At(int hour) => Day + Duration.FromHours(hour);

    private static Schedule NewSchedule() =>
        Schedule.Create(Guid.NewGuid(), " Day plan ", Day, Day + Duration.FromDays(1));

    [Fact]
    public void Create_StartsAsDraft_AndTrimsName()
    {
        var schedule = NewSchedule();

        schedule.Name.ShouldBe("Day plan");
        schedule.Status.ShouldBe(ScheduleStatus.Draft);
        schedule.PublishedAt.ShouldBeNull();
    }

    [Fact]
    public void Create_Validates()
    {
        Should.Throw<DomainException>(() => Schedule.Create(Guid.Empty, "n", Day, At(5)));
        Should.Throw<DomainException>(() => Schedule.Create(Guid.NewGuid(), " ", Day, At(5)));
        Should.Throw<DomainException>(() => Schedule.Create(Guid.NewGuid(), "n", At(5), At(5)));
    }

    [Fact]
    public void AddSlot_AddsSlotWithinPeriod()
    {
        var schedule = NewSchedule();
        var queueId = Guid.NewGuid();

        var slot = schedule.AddSlot(queueId, _sectorId, At(2), At(4), 1.5m);

        schedule.Slots.ShouldContain(slot);
        slot.ScheduleId.ShouldBe(schedule.Id);
        slot.Length.ShouldBe(Duration.FromHours(2));
    }

    [Fact]
    public void AddSlot_OutsidePeriod_Throws()
    {
        var schedule = NewSchedule();

        Should.Throw<DomainException>(() => schedule.AddSlot(Guid.NewGuid(), _sectorId, At(-1), At(1), 1m));
        Should.Throw<DomainException>(() => schedule.AddSlot(Guid.NewGuid(), _sectorId, At(23), At(25), 1m));
    }

    [Fact]
    public void AddSlot_InvalidSlot_Throws()
    {
        var schedule = NewSchedule();

        Should.Throw<DomainException>(() => schedule.AddSlot(Guid.NewGuid(), _sectorId, At(3), At(3), 1m));
        Should.Throw<DomainException>(() => schedule.AddSlot(Guid.NewGuid(), _sectorId, At(3), At(4), -1m));
        schedule.Slots.ShouldBeEmpty();
    }

    [Fact]
    public void AddSlot_OverlappingSameQueue_ThrowsConflict_ButAdjacentAndOtherQueuesAreFine()
    {
        var schedule = NewSchedule();
        var queueId = Guid.NewGuid();
        schedule.AddSlot(queueId, _sectorId, At(2), At(4), 1m);

        var ex = Should.Throw<DomainException>(() => schedule.AddSlot(queueId, _sectorId, At(3), At(5), 1m));
        ex.Kind.ShouldBe(DomainErrorKind.Conflict);

        Should.NotThrow(() => schedule.AddSlot(queueId, _sectorId, At(4), At(5), 1m));
        Should.NotThrow(() => schedule.AddSlot(Guid.NewGuid(), _sectorId, At(3), At(5), 1m));
    }

    [Fact]
    public void RemoveSlot_RemovesOrThrowsWhenUnknown()
    {
        var schedule = NewSchedule();
        var slot = schedule.AddSlot(Guid.NewGuid(), _sectorId, At(2), At(4), 1m);

        schedule.RemoveSlot(slot.Id);

        schedule.Slots.ShouldBeEmpty();
        Should.Throw<DomainException>(() => schedule.RemoveSlot(slot.Id));
    }

    [Fact]
    public void ClearSlots_RemovesAllSlots()
    {
        var schedule = NewSchedule();
        schedule.AddSlot(Guid.NewGuid(), _sectorId, At(2), At(4), 1m);
        schedule.AddSlot(Guid.NewGuid(), _sectorId, At(5), At(6), 1m);

        schedule.ClearSlots();

        schedule.Slots.ShouldBeEmpty();
    }

    [Fact]
    public void AddConstraint_ValidatesPerKind()
    {
        var schedule = NewSchedule();

        Should.NotThrow(() => schedule.AddConstraint(
            ScheduleConstraintKind.MaxOutageDuration, null, null, Duration.FromHours(2), null));
        Should.NotThrow(() => schedule.AddConstraint(
            ScheduleConstraintKind.MaxConcurrentLoad, null, _sectorId, null, 10m));

        Should.Throw<DomainException>(() => schedule.AddConstraint(
            ScheduleConstraintKind.MaxOutageDuration, null, null, null, null));
        Should.Throw<DomainException>(() => schedule.AddConstraint(
            ScheduleConstraintKind.MinGapBetweenOutages, null, null, Duration.Zero, null));
        Should.Throw<DomainException>(() => schedule.AddConstraint(
            ScheduleConstraintKind.MaxOutageDuration, null, null, Duration.FromHours(1), 5m));
        Should.Throw<DomainException>(() => schedule.AddConstraint(
            ScheduleConstraintKind.MaxConcurrentLoad, null, null, null, 0m));
        Should.Throw<DomainException>(() => schedule.AddConstraint(
            ScheduleConstraintKind.MaxConcurrentLoad, Guid.NewGuid(), null, null, 5m));
        Should.Throw<DomainException>(() => schedule.AddConstraint(
            (ScheduleConstraintKind)99, null, null, Duration.FromHours(1), null));
    }

    [Fact]
    public void RemoveConstraint_RemovesOrThrowsWhenUnknown()
    {
        var schedule = NewSchedule();
        var constraint = schedule.AddConstraint(
            ScheduleConstraintKind.MaxOutageDuration, null, null, Duration.FromHours(2), null);

        schedule.RemoveConstraint(constraint.Id);

        schedule.Constraints.ShouldBeEmpty();
        Should.Throw<DomainException>(() => schedule.RemoveConstraint(constraint.Id));
    }

    [Fact]
    public void MaxOutageDuration_FlagsOnlyLongOutages_AndRespectsQueueScope()
    {
        var schedule = NewSchedule();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        schedule.AddSlot(first, _sectorId, At(1), At(5), 1m);
        schedule.AddSlot(second, _sectorId, At(1), At(5), 1m);
        schedule.AddSlot(first, _sectorId, At(6), At(7), 1m);

        schedule.AddConstraint(ScheduleConstraintKind.MaxOutageDuration, first, null, Duration.FromHours(2), null);

        var violations = schedule.FindViolations();
        violations.Count.ShouldBe(1);
        violations.Single().Kind.ShouldBe(ScheduleConstraintKind.MaxOutageDuration);
        violations.Single().Message.ShouldContain(first.ToString());
    }

    [Fact]
    public void MinGapBetweenOutages_FlagsShortGaps()
    {
        var schedule = NewSchedule();
        var queueId = Guid.NewGuid();
        schedule.AddSlot(queueId, _sectorId, At(1), At(2), 1m);
        schedule.AddSlot(queueId, _sectorId, At(3), At(4), 1m);
        schedule.AddSlot(queueId, _sectorId, At(8), At(9), 1m);

        schedule.AddConstraint(ScheduleConstraintKind.MinGapBetweenOutages, null, null, Duration.FromHours(2), null);

        var violations = schedule.FindViolations();
        violations.Count.ShouldBe(1);
        violations.Single().Message.ShouldContain("60");
    }

    [Fact]
    public void MaxConcurrentLoad_FlagsWhenOverlappingLoadExceedsLimit()
    {
        var schedule = NewSchedule();
        schedule.AddSlot(Guid.NewGuid(), _sectorId, At(1), At(4), 6m);
        schedule.AddSlot(Guid.NewGuid(), _sectorId, At(3), At(5), 6m);

        schedule.AddConstraint(ScheduleConstraintKind.MaxConcurrentLoad, null, null, null, 10m);

        var violations = schedule.FindViolations();
        violations.Count.ShouldBe(1);
        violations.Single().Kind.ShouldBe(ScheduleConstraintKind.MaxConcurrentLoad);
    }

    [Fact]
    public void MaxConcurrentLoad_IgnoresNonOverlappingSlots_AndOtherSectors()
    {
        var schedule = NewSchedule();
        schedule.AddSlot(Guid.NewGuid(), _sectorId, At(1), At(3), 6m);
        schedule.AddSlot(Guid.NewGuid(), _sectorId, At(3), At(5), 6m);
        schedule.AddSlot(Guid.NewGuid(), Guid.NewGuid(), At(1), At(5), 50m);

        schedule.AddConstraint(ScheduleConstraintKind.MaxConcurrentLoad, null, _sectorId, null, 10m);

        schedule.FindViolations().ShouldBeEmpty();
    }

    [Fact]
    public void Publish_RequiresSlots()
    {
        var schedule = NewSchedule();

        Should.Throw<DomainException>(() => schedule.Publish(Now));
        schedule.Status.ShouldBe(ScheduleStatus.Draft);
    }

    [Fact]
    public void Publish_WithViolations_ThrowsConflict_AndStaysDraft()
    {
        var schedule = NewSchedule();
        schedule.AddSlot(Guid.NewGuid(), _sectorId, At(1), At(6), 1m);
        schedule.AddConstraint(ScheduleConstraintKind.MaxOutageDuration, null, null, Duration.FromHours(2), null);

        var ex = Should.Throw<DomainException>(() => schedule.Publish(Now));

        ex.Kind.ShouldBe(DomainErrorKind.Conflict);
        schedule.Status.ShouldBe(ScheduleStatus.Draft);
        schedule.Violations.Count.ShouldBe(1);
    }

    [Fact]
    public void Publish_SetsStatusAndTimestamp_ThenBecomesReadOnly()
    {
        var schedule = NewSchedule();
        var slot = schedule.AddSlot(Guid.NewGuid(), _sectorId, At(1), At(2), 1m);

        schedule.Publish(Now);

        schedule.Status.ShouldBe(ScheduleStatus.Published);
        schedule.PublishedAt.ShouldBe(Now);
        Should.Throw<DomainException>(() => schedule.Publish(Now)).Kind.ShouldBe(DomainErrorKind.Conflict);
        Should.Throw<DomainException>(() => schedule.Rename("x")).Kind.ShouldBe(DomainErrorKind.Conflict);
        Should.Throw<DomainException>(() => schedule.AddSlot(Guid.NewGuid(), _sectorId, At(3), At(4), 1m));
        Should.Throw<DomainException>(() => schedule.RemoveSlot(slot.Id));
        Should.Throw<DomainException>(() => schedule.ClearSlots());
        Should.Throw<DomainException>(() => schedule.AddConstraint(
            ScheduleConstraintKind.MaxOutageDuration, null, null, Duration.FromHours(1), null));
    }
}
