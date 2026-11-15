using Mapster;
using Microsoft.EntityFrameworkCore;
using NodaTime;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Calculations;
using PowerScheduler.Application.Features.Calculations.Dtos;
using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Enums;
using PowerScheduler.PluginContract;
using Shouldly;

namespace PowerScheduler.Tests.Features;

public sealed class CalculationsSliceTests
{
    private static readonly Instant Start = Instant.FromUtc(2026, 3, 1, 0, 0);

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=unused", npgsql => npgsql.UseNodaTime())
            .Options;
        return new AppDbContext(options, SystemClock.Instance);
    }

    [Fact]
    public void Job_AdaptsToResponse()
    {
        var job = ScheduleCalculationJob.Create(Guid.NewGuid(), Duration.FromMinutes(30));
        job.Start("weighted-greedy", Start);
        job.Complete(4, ["careful"], Start + Duration.FromSeconds(2));

        var response = job.Adapt<CalculationResponse>();

        response.Id.ShouldBe(job.Id);
        response.RegionId.ShouldBe(job.RegionId);
        response.SolverKey.ShouldBe("weighted-greedy");
        response.Status.ShouldBe(CalculationStatus.Succeeded);
        response.SlotLength.ShouldBe(Duration.FromMinutes(30));
        response.ResultSlotCount.ShouldBe(4);
        response.Warnings.ShouldBe(["careful"]);
        response.StartedAt.ShouldBe(Start);
        response.FinishedAt.ShouldBe(Start + Duration.FromSeconds(2));
    }

    [Fact]
    public void Model_MapsJobsAndPlugins()
    {
        using var context = CreateContext();

        context.Model.FindEntityType(typeof(ScheduleCalculationJob))!.GetTableName()
            .ShouldBe("schedule_calculation_jobs");
        context.Model.FindEntityType(typeof(Plugin))!.GetTableName().ShouldBe("plugins");

        var fileName = context.Model.FindEntityType(typeof(Plugin))!.FindProperty(nameof(Plugin.FileName))!;
        context.Model.FindEntityType(typeof(Plugin))!.GetIndexes()
            .ShouldContain(i => i.IsUnique && i.Properties.Contains(fileName));
    }

    [Fact]
    public void SlotGrid_CoversPeriodAndTruncatesLastSlot()
    {
        var slots = CalculationSlotGrid.Build(Start, Start + Duration.FromMinutes(150), Duration.FromHours(1));

        slots.Select(s => s.Index).ShouldBe([0, 1, 2]);
        slots[0].Interval.Start.ShouldBe(Start);
        slots[1].Interval.Start.ShouldBe(slots[0].Interval.End);
        slots[2].Interval.Duration.ShouldBe(Duration.FromMinutes(30));
        slots[2].Interval.End.ShouldBe(Start + Duration.FromMinutes(150));
    }

    [Fact]
    public void SlotGrid_RejectsNonPositiveSlotLength()
    {
        Should.Throw<ArgumentOutOfRangeException>(
            () => CalculationSlotGrid.Build(Start, Start + Duration.FromHours(1), Duration.Zero));
    }

    [Fact]
    public void OutageMerger_MergesAdjacentSlotsPerQueue()
    {
        var slots = CalculationSlotGrid.Build(Start, Start + Duration.FromHours(8), Duration.FromHours(1));
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();

        var outages = OutageMerger.Merge(
            [
                new OutageAssignment { QueueId = a, SlotIndex = 2 },
                new OutageAssignment { QueueId = a, SlotIndex = 0 },
                new OutageAssignment { QueueId = a, SlotIndex = 1 },
                new OutageAssignment { QueueId = a, SlotIndex = 5 },
                new OutageAssignment { QueueId = b, SlotIndex = 1 },
                new OutageAssignment { QueueId = b, SlotIndex = 1 }
            ],
            slots);

        outages.Count.ShouldBe(3);
        var firstA = outages.First(o => o.QueueId == a);
        firstA.StartsAt.ShouldBe(Start);
        firstA.EndsAt.ShouldBe(Start + Duration.FromHours(3));
        outages.Single(o => o.QueueId == b).EndsAt.ShouldBe(Start + Duration.FromHours(2));
        outages.Last(o => o.QueueId == a).StartsAt.ShouldBe(Start + Duration.FromHours(5));
        outages.Select(o => o.StartsAt).ShouldBeInOrder();
    }

    [Fact]
    public void OutageMerger_WithNoAssignments_ReturnsNothing()
    {
        OutageMerger.Merge([], CalculationSlotGrid.Build(Start, Start + Duration.FromHours(2), Duration.FromHours(1)))
            .ShouldBeEmpty();
    }

    [Fact]
    public async Task Queue_DeliversJobsInOrder()
    {
        var queue = new ChannelCalculationQueue();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();

        await queue.EnqueueAsync(first, CancellationToken.None);
        await queue.EnqueueAsync(second, CancellationToken.None);

        (await queue.DequeueAsync(CancellationToken.None)).ShouldBe(first);
        (await queue.DequeueAsync(CancellationToken.None)).ShouldBe(second);
    }

    [Fact]
    public async Task Queue_DequeueWaitsUntilCancelledWhenEmpty()
    {
        var queue = new ChannelCalculationQueue();
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Should.ThrowAsync<OperationCanceledException>(async () => await queue.DequeueAsync(cts.Token));
    }
}
