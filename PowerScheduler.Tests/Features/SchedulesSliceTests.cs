using Mapster;
using Microsoft.EntityFrameworkCore;
using NodaTime;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Schedules.Dtos;
using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Enums;
using Shouldly;

namespace PowerScheduler.Tests.Features;

public sealed class SchedulesSliceTests
{
    private static readonly Instant Day = Instant.FromUtc(2026, 3, 1, 0, 0);

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=unused", npgsql => npgsql.UseNodaTime())
            .Options;
        return new AppDbContext(options, SystemClock.Instance);
    }

    [Fact]
    public void Schedule_AdaptsToDetailsResponseWithSlots()
    {
        var schedule = Schedule.CreatePublished(Guid.NewGuid(), "Plan", Day, Day + Duration.FromDays(1), Day);
        var sectorId = Guid.NewGuid();
        schedule.RebuildFrom(
            Day,
            [new PlannedOutage(Guid.NewGuid(), sectorId, Day + Duration.FromHours(1), Day + Duration.FromHours(5), 2m)]);

        var response = schedule.Adapt<ScheduleDetailsResponse>();

        response.Name.ShouldBe("Plan");
        response.Status.ShouldBe(ScheduleStatus.Published);
        response.PublishedAt.ShouldBe(Day);
        response.Slots.Single().GridSectorId.ShouldBe(sectorId);
    }

    [Fact]
    public void Model_MapsScheduleTablesAndOnePerRegionAndDay()
    {
        using var context = CreateContext();

        var schedule = context.Model.FindEntityType(typeof(Schedule))!;
        schedule.GetTableName().ShouldBe("schedules");
        context.Model.FindEntityType(typeof(ScheduleSlot))!.GetTableName().ShouldBe("schedule_slots");
        context.Model.FindEntityType(typeof(ScheduleSlot))!.FindProperty(nameof(ScheduleSlot.Length)).ShouldBeNull();

        var regionId = schedule.FindProperty(nameof(Schedule.RegionId))!;
        var startsAt = schedule.FindProperty(nameof(Schedule.StartsAt))!;
        schedule.GetIndexes().ShouldContain(i =>
            i.IsUnique && i.Properties.SequenceEqual(new[] { regionId, startsAt }));
    }

    [Fact]
    public void Model_NoLongerHasManualScheduleParts()
    {
        using var context = CreateContext();

        context.Model.GetEntityTypes().Select(t => t.GetTableName())
            .ShouldNotContain("schedule_constraints");
        context.Model.GetEntityTypes().Select(t => t.GetTableName())
            .ShouldNotContain("public_holidays");
    }
}
