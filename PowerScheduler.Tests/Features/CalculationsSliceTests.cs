using FluentValidation;
using Mapster;
using Microsoft.EntityFrameworkCore;
using NodaTime;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Calculations;
using PowerScheduler.Application.Features.Calculations.Dtos;
using PowerScheduler.Application.Features.Calculations.Solvers;
using PowerScheduler.Application.Features.Calculations.Validators;
using PowerScheduler.Application.Features.Plugins.Services;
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

    private sealed class FakeAvailability : IPluginAvailabilityService
    {
        private readonly PluginAvailability _availability;

        public FakeAvailability(params string[] disabledSolverKeys)
        {
            _availability = new PluginAvailability
            {
                DisabledFactorKeys = new HashSet<string>(),
                DisabledSolverKeys = disabledSolverKeys.ToHashSet()
            };
        }

        public Task<PluginAvailability> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult(_availability);
    }

    private static CreateCalculationValidatorHarness Harness(params string[] disabledSolverKeys)
    {
        var validator = new CreateCalculationRequestValidator(
            CreateContext(),
            [new WeightedGreedySolver(), new RoundRobinFairnessSolver()],
            new FakeAvailability(disabledSolverKeys));
        return new CreateCalculationValidatorHarness(validator);
    }

    private sealed class CreateCalculationValidatorHarness
    {
        private readonly CreateCalculationRequestValidator _validator;

        public CreateCalculationValidatorHarness(CreateCalculationRequestValidator validator)
        {
            _validator = validator;
        }

        public async Task<HashSet<string>> InvalidPropertiesAsync(CreateCalculationRequest request)
        {
            var result = await _validator.ValidateAsync(request);
            return result.Errors.Select(e => e.PropertyName).ToHashSet();
        }
    }

    private static CreateCalculationRequest Request(
        string solverKey = "weighted-greedy",
        Duration? slotLength = null,
        int perQueue = 1,
        int concurrent = 1) => new()
    {
        // An empty schedule id keeps the validator from querying the database.
        ScheduleId = Guid.Empty,
        SolverKey = solverKey,
        SlotLength = slotLength ?? Duration.FromHours(1),
        OutageSlotsPerQueue = perQueue,
        MaxConcurrentQueues = concurrent
    };

    [Fact]
    public async Task Validator_AcceptsKnownSolverAndSaneParameters()
    {
        var invalid = await Harness().InvalidPropertiesAsync(Request());

        invalid.ShouldBe([nameof(CreateCalculationRequest.ScheduleId)]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("no-such-solver")]
    public async Task Validator_RejectsMissingOrUnknownSolver(string key)
    {
        var invalid = await Harness().InvalidPropertiesAsync(Request(key));

        invalid.ShouldContain(nameof(CreateCalculationRequest.SolverKey));
    }

    [Fact]
    public async Task Validator_RejectsSolverOfDisabledPlugin()
    {
        var invalid = await Harness("weighted-greedy").InvalidPropertiesAsync(Request("weighted-greedy"));

        invalid.ShouldContain(nameof(CreateCalculationRequest.SolverKey));
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(5, true)]
    [InlineData(60 * 24, true)]
    [InlineData(60 * 24 + 1, false)]
    public async Task Validator_BoundsSlotLength(int minutes, bool valid)
    {
        var invalid = await Harness().InvalidPropertiesAsync(Request(slotLength: Duration.FromMinutes(minutes)));

        invalid.Contains(nameof(CreateCalculationRequest.SlotLength)).ShouldBe(!valid);
    }

    [Theory]
    [InlineData(0, 1, false)]
    [InlineData(1, 0, false)]
    [InlineData(1001, 1, false)]
    [InlineData(1, 1001, false)]
    [InlineData(1000, 1000, true)]
    public async Task Validator_BoundsCounts(int perQueue, int concurrent, bool valid)
    {
        var invalid = await Harness().InvalidPropertiesAsync(Request(perQueue: perQueue, concurrent: concurrent));

        (invalid.Contains(nameof(CreateCalculationRequest.OutageSlotsPerQueue))
         || invalid.Contains(nameof(CreateCalculationRequest.MaxConcurrentQueues))).ShouldBe(!valid);
    }

    [Fact]
    public void Request_DefaultsAreConservative()
    {
        var request = new CreateCalculationRequest { ScheduleId = Guid.NewGuid(), SolverKey = "weighted-greedy" };

        request.SlotLength.ShouldBe(Duration.FromHours(1));
        request.OutageSlotsPerQueue.ShouldBe(1);
        request.MaxConcurrentQueues.ShouldBe(1);
    }

    [Fact]
    public void Job_AdaptsToResponse()
    {
        var job = ScheduleCalculationJob.Create(Guid.NewGuid(), "weighted-greedy", Duration.FromMinutes(30), 3, 2);
        job.Start(Start);
        job.Complete(4, ["careful"], Start + Duration.FromSeconds(2));

        var response = job.Adapt<CalculationResponse>();

        response.Id.ShouldBe(job.Id);
        response.ScheduleId.ShouldBe(job.ScheduleId);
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
