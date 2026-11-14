using Mapster;
using Microsoft.EntityFrameworkCore;
using NodaTime;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Schedules.Dtos;
using PowerScheduler.Application.Features.Schedules.Validators;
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
    public void Schedule_AdaptsToDetailsResponseWithSlotsConstraintsAndViolations()
    {
        var schedule = Schedule.Create(Guid.NewGuid(), "Plan", Day, Day + Duration.FromDays(1));
        var sectorId = Guid.NewGuid();
        schedule.AddSlot(Guid.NewGuid(), sectorId, Day + Duration.FromHours(1), Day + Duration.FromHours(5), 2m);
        schedule.AddConstraint(ScheduleConstraintKind.MaxOutageDuration, null, null, Duration.FromHours(2), null);

        var response = schedule.Adapt<ScheduleDetailsResponse>();

        response.Name.ShouldBe("Plan");
        response.Status.ShouldBe(ScheduleStatus.Draft);
        response.Slots.Single().GridSectorId.ShouldBe(sectorId);
        response.Constraints.Single().DurationLimit.ShouldBe(Duration.FromHours(2));
        response.Violations.Single().Kind.ShouldBe(ScheduleConstraintKind.MaxOutageDuration);
    }

    [Fact]
    public void Model_MapsScheduleTablesAndIgnoresComputedMembers()
    {
        using var context = CreateContext();

        context.Model.FindEntityType(typeof(Schedule))!.GetTableName().ShouldBe("schedules");
        context.Model.FindEntityType(typeof(ScheduleSlot))!.GetTableName().ShouldBe("schedule_slots");
        context.Model.FindEntityType(typeof(ScheduleConstraint))!.GetTableName().ShouldBe("schedule_constraints");
        context.Model.FindEntityType(typeof(Schedule))!.FindProperty(nameof(Schedule.Violations)).ShouldBeNull();
        context.Model.FindEntityType(typeof(ScheduleSlot))!.FindProperty(nameof(ScheduleSlot.Length)).ShouldBeNull();
    }

    [Theory]
    [InlineData(0, 24, true)]
    [InlineData(0, 0, false)]
    [InlineData(5, 1, false)]
    public void UpdateAndSlotValidators_CheckPeriod(int startHour, int endHour, bool valid)
    {
        var slot = new AddScheduleSlotRequest
        {
            QueueId = Guid.NewGuid(),
            StartsAt = Day + Duration.FromHours(startHour),
            EndsAt = Day + Duration.FromHours(endHour)
        };

        new AddScheduleSlotRequestValidator().Validate(slot).IsValid.ShouldBe(valid);
    }

    [Fact]
    public void AddSlotValidator_RequiresQueue()
    {
        var slot = new AddScheduleSlotRequest
        {
            QueueId = Guid.Empty,
            StartsAt = Day,
            EndsAt = Day + Duration.FromHours(1)
        };

        new AddScheduleSlotRequestValidator().Validate(slot).IsValid.ShouldBeFalse();
    }

    [Theory]
    [InlineData(ScheduleConstraintKind.MaxOutageDuration, 2, null, true)]
    [InlineData(ScheduleConstraintKind.MaxOutageDuration, null, null, false)]
    [InlineData(ScheduleConstraintKind.MaxOutageDuration, 0, null, false)]
    [InlineData(ScheduleConstraintKind.MaxOutageDuration, 2, 5, false)]
    [InlineData(ScheduleConstraintKind.MinGapBetweenOutages, 1, null, true)]
    [InlineData(ScheduleConstraintKind.MaxConcurrentLoad, null, 10, true)]
    [InlineData(ScheduleConstraintKind.MaxConcurrentLoad, null, null, false)]
    [InlineData(ScheduleConstraintKind.MaxConcurrentLoad, null, 0, false)]
    [InlineData(ScheduleConstraintKind.MaxConcurrentLoad, 2, 10, false)]
    [InlineData((ScheduleConstraintKind)99, 2, null, false)]
    public void ConstraintValidator_ChecksFieldsPerKind(
        ScheduleConstraintKind kind,
        int? hours,
        int? load,
        bool valid)
    {
        var request = new AddScheduleConstraintRequest
        {
            Kind = kind,
            DurationLimit = hours is null ? null : Duration.FromHours(hours.Value),
            LoadLimitMw = load
        };

        new AddScheduleConstraintRequestValidator().Validate(request).IsValid.ShouldBe(valid);
    }

    [Fact]
    public void ConstraintValidator_RejectsQueueScopeForLoadAndSectorScopeForDuration()
    {
        var load = new AddScheduleConstraintRequest
        {
            Kind = ScheduleConstraintKind.MaxConcurrentLoad,
            LoadLimitMw = 5,
            QueueId = Guid.NewGuid()
        };
        var duration = new AddScheduleConstraintRequest
        {
            Kind = ScheduleConstraintKind.MaxOutageDuration,
            DurationLimit = Duration.FromHours(1),
            GridSectorId = Guid.NewGuid()
        };
        var validator = new AddScheduleConstraintRequestValidator();

        validator.Validate(load).IsValid.ShouldBeFalse();
        validator.Validate(duration).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void UpdateScheduleValidator_RequiresName()
    {
        var validator = new UpdateScheduleRequestValidator();

        validator.Validate(new UpdateScheduleRequest { Name = "Plan" }).IsValid.ShouldBeTrue();
        validator.Validate(new UpdateScheduleRequest { Name = " " }).IsValid.ShouldBeFalse();
    }
}
