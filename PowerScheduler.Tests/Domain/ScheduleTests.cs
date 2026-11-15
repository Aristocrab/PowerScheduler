using NodaTime;
using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.Domain.Enums;
using Shouldly;

namespace PowerScheduler.Tests.Domain;

public sealed class ScheduleTests
{
    private static readonly Instant Day = Instant.FromUtc(2026, 3, 1, 0, 0);

    private static Schedule NewSchedule() =>
        Schedule.CreatePublished(Guid.NewGuid(), "Plan", Day, Day + Duration.FromDays(1), Day);

    private static PlannedOutage Outage(Guid queueId, int fromHour, int toHour, decimal load = 5m) =>
        new(queueId, Guid.NewGuid(), Day + Duration.FromHours(fromHour), Day + Duration.FromHours(toHour), load);

    [Fact]
    public void CreatePublished_IsPublishedImmediatelyAndTrimsTheName()
    {
        var regionId = Guid.NewGuid();

        var schedule = Schedule.CreatePublished(regionId, "  Plan  ", Day, Day + Duration.FromDays(1), Day);

        schedule.RegionId.ShouldBe(regionId);
        schedule.Name.ShouldBe("Plan");
        schedule.Status.ShouldBe(ScheduleStatus.Published);
        schedule.PublishedAt.ShouldBe(Day);
        schedule.Slots.ShouldBeEmpty();
    }

    [Fact]
    public void CreatePublished_RejectsInvalidInput()
    {
        Should.Throw<DomainException>(() => Schedule.CreatePublished(Guid.Empty, "Plan", Day, Day + Duration.FromDays(1), Day));
        Should.Throw<DomainException>(() => Schedule.CreatePublished(Guid.NewGuid(), " ", Day, Day + Duration.FromDays(1), Day));
        Should.Throw<DomainException>(() => Schedule.CreatePublished(Guid.NewGuid(), "Plan", Day, Day, Day));
        Should.Throw<DomainException>(() => Schedule.CreatePublished(Guid.NewGuid(), "Plan", Day, Day - Duration.FromHours(1), Day));
    }

    [Fact]
    public void RebuildFrom_AddsTheOutages()
    {
        var schedule = NewSchedule();
        var queue = Guid.NewGuid();

        schedule.RebuildFrom(Day, [Outage(queue, 2, 4, 7.5m)]);

        var slot = schedule.Slots.Single();
        slot.QueueId.ShouldBe(queue);
        slot.StartsAt.ShouldBe(Day + Duration.FromHours(2));
        slot.EndsAt.ShouldBe(Day + Duration.FromHours(4));
        slot.LoadMw.ShouldBe(7.5m);
    }

    [Fact]
    public void RebuildFrom_ReplacesOutagesFromTheCutoffAndShortensTheOneInProgress()
    {
        var schedule = NewSchedule();
        var finished = Guid.NewGuid();
        var running = Guid.NewGuid();
        var future = Guid.NewGuid();
        schedule.RebuildFrom(Day, [Outage(finished, 0, 2), Outage(running, 5, 8), Outage(future, 10, 12)]);
        var cutoff = Day + Duration.FromHours(6);

        var replacement = Guid.NewGuid();
        schedule.RebuildFrom(cutoff, [Outage(replacement, 14, 16)]);

        schedule.Slots.Select(s => s.QueueId).ShouldBe([finished, running, replacement], ignoreOrder: true);
        schedule.Slots.ShouldNotContain(s => s.QueueId == future);
        var shortened = schedule.Slots.Single(s => s.QueueId == running);
        shortened.StartsAt.ShouldBe(Day + Duration.FromHours(5));
        shortened.EndsAt.ShouldBe(cutoff);
        schedule.Slots.Single(s => s.QueueId == finished).EndsAt.ShouldBe(Day + Duration.FromHours(2));
    }

    [Fact]
    public void RebuildFrom_CutsAnOutageInProgressWhenTheNewPlanKeepsThePowerOn()
    {
        var schedule = NewSchedule();
        var queue = Guid.NewGuid();
        schedule.RebuildFrom(Day, [Outage(queue, 20, 23)]);
        var now = Day + Duration.FromHours(20) + Duration.FromMinutes(44);

        schedule.RebuildFrom(now, []);

        var slot = schedule.Slots.Single();
        slot.StartsAt.ShouldBe(Day + Duration.FromHours(20));
        slot.EndsAt.ShouldBe(now);
    }

    [Fact]
    public void RebuildFrom_LeavesAnOutageThatEndsExactlyAtTheCutoff()
    {
        var schedule = NewSchedule();
        schedule.RebuildFrom(Day, [Outage(Guid.NewGuid(), 4, 6)]);

        schedule.RebuildFrom(Day + Duration.FromHours(6), []);

        schedule.Slots.Single().EndsAt.ShouldBe(Day + Duration.FromHours(6));
    }

    [Fact]
    public void RebuildFrom_KeepsHistoryWhenNothingNewIsPlanned()
    {
        var schedule = NewSchedule();
        schedule.RebuildFrom(Day, [Outage(Guid.NewGuid(), 1, 3), Outage(Guid.NewGuid(), 20, 22)]);

        schedule.RebuildFrom(Day + Duration.FromHours(12), []);

        schedule.Slots.Count.ShouldBe(1);
        schedule.Slots.Single().StartsAt.ShouldBe(Day + Duration.FromHours(1));
    }

    [Fact]
    public void RebuildFrom_RejectsOutagesStartingBeforeTheCutoff()
    {
        var schedule = NewSchedule();

        Should.Throw<DomainException>(() => schedule.RebuildFrom(Day + Duration.FromHours(5), [Outage(Guid.NewGuid(), 3, 6)]));
    }

    [Fact]
    public void RebuildFrom_RejectsOutagesOutsideThePeriod()
    {
        var schedule = NewSchedule();

        Should.Throw<DomainException>(() => schedule.RebuildFrom(Day, [Outage(Guid.NewGuid(), 22, 26)]));
    }

    [Fact]
    public void RebuildFrom_RejectsOverlappingOutagesOfTheSameQueue()
    {
        var schedule = NewSchedule();
        var queue = Guid.NewGuid();

        var error = Should.Throw<DomainException>(
            () => schedule.RebuildFrom(Day, [Outage(queue, 2, 5), Outage(queue, 4, 6)]));

        error.Kind.ShouldBe(DomainErrorKind.Conflict);
    }

    [Fact]
    public void RebuildFrom_AllowsDifferentQueuesAtTheSameTime()
    {
        var schedule = NewSchedule();

        schedule.RebuildFrom(Day, [Outage(Guid.NewGuid(), 2, 5), Outage(Guid.NewGuid(), 3, 6)]);

        schedule.Slots.Count.ShouldBe(2);
    }
}
