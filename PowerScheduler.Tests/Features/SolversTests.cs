using NodaTime;
using PowerScheduler.Application.Features.Calculations;
using PowerScheduler.Application.Features.Calculations.Solvers;
using PowerScheduler.Domain.Enums;
using PowerScheduler.PluginContract;
using Shouldly;

namespace PowerScheduler.Tests.Features;

public sealed class SolversTests
{
    private static readonly Instant Start = Instant.FromUtc(2026, 3, 1, 0, 0);

    private static IReadOnlyList<SlotDescriptor> Slots(int count) =>
        CalculationSlotGrid.Build(Start, Start + Duration.FromHours(count), Duration.FromHours(1));

    private static QueueDescriptor Queue(
        int number,
        ConsumerPriority priority = ConsumerPriority.Normal,
        decimal loadMw = 1m,
        Guid? sectorId = null) => new()
    {
        QueueId = Guid.NewGuid(),
        GridSectorId = sectorId ?? Guid.Empty,
        Number = number,
        PriorityLevel = (int)priority,
        LoadMw = loadMw
    };

    private static WeightedFactorScores Factor(double weight, params double[] tolerances) => new()
    {
        FactorKey = "test",
        Weight = weight,
        Scores = tolerances.Select((t, i) => new SlotScore { SlotIndex = i, Tolerance = t }).ToList()
    };

    private static SchedulingProblem Problem(
        int slotCount,
        IReadOnlyList<QueueDescriptor> queues,
        IReadOnlyList<WeightedFactorScores>? factors = null,
        IReadOnlyList<ConstraintDescriptor>? constraints = null,
        int perQueue = 1,
        int maxConcurrent = 1) => new()
    {
        RegionId = Guid.NewGuid(),
        Period = new Interval(Start, Start + Duration.FromHours(slotCount)),
        Slots = Slots(slotCount),
        Queues = queues,
        Constraints = constraints ?? [],
        FactorScores = factors ?? [],
        OutageSlotsPerQueue = perQueue,
        MaxConcurrentQueues = maxConcurrent
    };

    public static TheoryData<IScheduleSolver> Solvers() =>
    [
        new WeightedGreedySolver(),
        new RoundRobinFairnessSolver()
    ];

    [Fact]
    public void Solvers_ExposeKebabCaseKeys()
    {
        PluginKey.IsValid(new WeightedGreedySolver().Key).ShouldBeTrue();
        PluginKey.IsValid(new RoundRobinFairnessSolver().Key).ShouldBeTrue();
        new RoundRobinFairnessSolver().Key.ShouldBe("round-robin-fairness");
        new WeightedGreedySolver().Key.ShouldBe("weighted-greedy");
    }

    [Fact]
    public void CombinedTolerance_IsWeightedAverage()
    {
        var problem = Problem(
            2,
            [],
            [Factor(1.0, 1.0, 0.0), Factor(3.0, 0.0, 1.0)]);

        var result = SolverSupport.CombinedTolerance(problem);

        result[0].ShouldBe(0.25, 1e-9);
        result[1].ShouldBe(0.75, 1e-9);
    }

    [Fact]
    public void CombinedTolerance_WithoutFactors_IsNeutral()
    {
        SolverSupport.CombinedTolerance(Problem(3, []))
            .ShouldAllBe(value => value == SolverSupport.NeutralTolerance);
    }

    [Fact]
    public void CombinedTolerance_MissingSlotScoreIsNeutral()
    {
        var problem = Problem(2, [], [Factor(1.0, 1.0)]);

        var result = SolverSupport.CombinedTolerance(problem);

        result[0].ShouldBe(1.0);
        result[1].ShouldBe(SolverSupport.NeutralTolerance);
    }

    [Fact]
    public void EligibleQueues_ExcludesCriticalAndOrdersByPriorityThenNumber()
    {
        var critical = Queue(1, ConsumerPriority.Critical);
        var high = Queue(2, ConsumerPriority.High);
        var lowB = Queue(5, ConsumerPriority.Low);
        var lowA = Queue(3, ConsumerPriority.Low);

        var result = SolverSupport.EligibleQueues(Problem(1, [critical, high, lowB, lowA]));

        result.Select(q => q.QueueId).ShouldBe([lowA.QueueId, lowB.QueueId, high.QueueId]);
    }

    [Fact]
    public async Task WeightedGreedy_PicksBestToleratedSlots()
    {
        var first = Queue(1);
        var second = Queue(2);
        var problem = Problem(4, [first, second], [Factor(1.0, 0.1, 0.9, 0.8, 0.2)]);

        var solution = await new WeightedGreedySolver().SolveAsync(problem, CancellationToken.None);

        solution.Assignments.Select(a => (a.QueueId, a.SlotIndex))
            .ShouldBe([(first.QueueId, 1), (second.QueueId, 2)]);
        solution.Warnings.ShouldBeEmpty();
    }

    [Fact]
    public async Task WeightedGreedy_PrefersLowerPriorityConsumersWhenSlotsAreScarce()
    {
        var important = Queue(1, ConsumerPriority.High);
        var expendable = Queue(2, ConsumerPriority.Low);
        var problem = Problem(1, [important, expendable]);

        var solution = await new WeightedGreedySolver().SolveAsync(problem, CancellationToken.None);

        solution.Assignments.Single().QueueId.ShouldBe(expendable.QueueId);
        solution.Warnings.Single().ShouldContain("Queue 1");
    }

    [Theory]
    [MemberData(nameof(Solvers))]
    public async Task Solvers_NeverSwitchOffCriticalQueues(IScheduleSolver solver)
    {
        var critical = Queue(1, ConsumerPriority.Critical);
        var normal = Queue(2);
        var problem = Problem(4, [critical, normal], perQueue: 2);

        var solution = await solver.SolveAsync(problem, CancellationToken.None);

        solution.Assignments.ShouldNotContain(a => a.QueueId == critical.QueueId);
        solution.Assignments.Count(a => a.QueueId == normal.QueueId).ShouldBe(2);
    }

    [Theory]
    [MemberData(nameof(Solvers))]
    public async Task Solvers_RespectMaxConcurrentQueues(IScheduleSolver solver)
    {
        var queues = Enumerable.Range(1, 5).Select(n => Queue(n)).ToList();
        var problem = Problem(10, queues, perQueue: 2, maxConcurrent: 2);

        var solution = await solver.SolveAsync(problem, CancellationToken.None);

        solution.Assignments.Count.ShouldBe(10);
        solution.Assignments.GroupBy(a => a.SlotIndex).ShouldAllBe(g => g.Count() <= 2);
        solution.Assignments.GroupBy(a => a.QueueId).ShouldAllBe(g => g.Count() == 2);
        solution.Warnings.ShouldBeEmpty();
    }

    [Theory]
    [MemberData(nameof(Solvers))]
    public async Task Solvers_ReportUnmetDemand(IScheduleSolver solver)
    {
        var queues = Enumerable.Range(1, 3).Select(n => Queue(n)).ToList();
        var problem = Problem(2, queues, maxConcurrent: 1);

        var solution = await solver.SolveAsync(problem, CancellationToken.None);

        solution.Assignments.Count.ShouldBe(2);
        solution.Warnings.Count.ShouldBe(1);
    }

    [Theory]
    [MemberData(nameof(Solvers))]
    public async Task Solvers_HandleEmptyProblems(IScheduleSolver solver)
    {
        var noQueues = await solver.SolveAsync(Problem(4, []), CancellationToken.None);
        var noSlots = await solver.SolveAsync(Problem(0, [Queue(1)]), CancellationToken.None);

        noQueues.Assignments.ShouldBeEmpty();
        noSlots.Assignments.ShouldBeEmpty();
        noSlots.Warnings.Count.ShouldBe(1);
    }

    [Theory]
    [MemberData(nameof(Solvers))]
    public async Task Solvers_AreDeterministic(IScheduleSolver solver)
    {
        var queues = Enumerable.Range(1, 4).Select(n => Queue(n)).ToList();
        var problem = Problem(12, queues, [Factor(1.0, 0.3, 0.9, 0.9, 0.1, 0.5, 0.5, 0.2, 0.8, 0.6, 0.4, 0.7, 0.0)], perQueue: 2);

        var a = await solver.SolveAsync(problem, CancellationToken.None);
        var b = await solver.SolveAsync(problem, CancellationToken.None);

        a.Assignments.Select(x => (x.QueueId, x.SlotIndex)).ShouldBe(b.Assignments.Select(x => (x.QueueId, x.SlotIndex)));
    }

    [Theory]
    [MemberData(nameof(Solvers))]
    public async Task Solvers_HonourCancellation(IScheduleSolver solver)
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var problem = Problem(4, [Queue(1)]);

        await Should.ThrowAsync<OperationCanceledException>(() => solver.SolveAsync(problem, cts.Token));
    }

    [Theory]
    [MemberData(nameof(Solvers))]
    public async Task Solvers_RespectMaxOutageDurationByMergingAdjacentSlots(IScheduleSolver solver)
    {
        var queue = Queue(1);
        var constraint = new ConstraintDescriptor
        {
            Kind = ConstraintKind.MaxOutageDuration,
            Duration = Duration.FromHours(2)
        };
        var problem = Problem(8, [queue], constraints: [constraint], perQueue: 4);

        var solution = await solver.SolveAsync(problem, CancellationToken.None);
        var outages = OutageMerger.Merge(solution.Assignments, problem.Slots);

        outages.ShouldAllBe(o => o.EndsAt - o.StartsAt <= Duration.FromHours(2));
    }

    [Fact]
    public async Task WeightedGreedy_RespectsMinimumGapBetweenOutages()
    {
        var queue = Queue(1);
        var constraint = new ConstraintDescriptor
        {
            Kind = ConstraintKind.MinGapBetweenOutages,
            Duration = Duration.FromHours(2)
        };
        var problem = Problem(8, [queue], constraints: [constraint], perQueue: 3);

        var solution = await new WeightedGreedySolver().SolveAsync(problem, CancellationToken.None);
        var outages = OutageMerger.Merge(solution.Assignments, problem.Slots);

        for (var i = 1; i < outages.Count; i++)
        {
            (outages[i].StartsAt - outages[i - 1].EndsAt).ShouldBeGreaterThanOrEqualTo(Duration.FromHours(2));
        }
    }

    [Theory]
    [MemberData(nameof(Solvers))]
    public async Task Solvers_RespectMaxConcurrentLoad(IScheduleSolver solver)
    {
        var a = Queue(1, loadMw: 5m);
        var b = Queue(2, loadMw: 5m);
        var constraint = new ConstraintDescriptor { Kind = ConstraintKind.MaxConcurrentLoad, LoadMw = 6m };
        var problem = Problem(4, [a, b], constraints: [constraint], maxConcurrent: 2);

        var solution = await solver.SolveAsync(problem, CancellationToken.None);

        solution.Assignments.GroupBy(x => x.SlotIndex).ShouldAllBe(g => g.Count() == 1);
    }

    [Fact]
    public async Task MaxConcurrentLoad_IsScopedToGridSector()
    {
        var sectorA = Guid.NewGuid();
        var sectorB = Guid.NewGuid();
        var a = Queue(1, loadMw: 5m, sectorId: sectorA);
        var b = Queue(2, loadMw: 5m, sectorId: sectorA);
        var c = Queue(3, loadMw: 5m, sectorId: sectorB);
        var constraint = new ConstraintDescriptor
        {
            Kind = ConstraintKind.MaxConcurrentLoad,
            GridSectorId = sectorA,
            LoadMw = 6m
        };
        var problem = Problem(1, [a, b, c], constraints: [constraint], maxConcurrent: 3);

        var solution = await new WeightedGreedySolver().SolveAsync(problem, CancellationToken.None);

        solution.Assignments.Select(x => x.QueueId).ShouldBe([a.QueueId, c.QueueId], ignoreOrder: true);
    }

    [Fact]
    public async Task RoundRobin_SharesOutagesEvenlyAcrossBestSlots()
    {
        var queues = Enumerable.Range(1, 3).Select(n => Queue(n)).ToList();
        var problem = Problem(6, queues, [Factor(1.0, 0.1, 0.9, 0.9, 0.9, 0.1, 0.1)], perQueue: 1);

        var solution = await new RoundRobinFairnessSolver().SolveAsync(problem, CancellationToken.None);

        solution.Assignments.Select(a => a.SlotIndex).Order().ShouldBe([1, 2, 3]);
        solution.Assignments.Select(a => a.QueueId).ShouldBe(queues.Select(q => q.QueueId), ignoreOrder: true);
    }

    [Fact]
    public async Task RoundRobin_WithNoSlotLimit_DoesNotOverflowOnHugeConcurrency()
    {
        var queues = Enumerable.Range(1, 3).Select(n => Queue(n)).ToList();
        var problem = Problem(4, queues, maxConcurrent: int.MaxValue);

        var solution = await new RoundRobinFairnessSolver().SolveAsync(problem, CancellationToken.None);

        solution.Assignments.Count.ShouldBe(3);
        solution.Assignments.Select(a => a.SlotIndex).Distinct().Count().ShouldBe(1);
    }

    [Fact]
    public void ConstraintGuard_RejectsDuplicateAssignment()
    {
        var queue = Queue(1);
        var guard = new ConstraintGuard(Problem(3, [queue]));

        guard.CanAssign(queue, 0).ShouldBeTrue();
        guard.Assign(queue, 0);

        guard.IsAssigned(queue.QueueId, 0).ShouldBeTrue();
        guard.CountAt(0).ShouldBe(1);
        guard.CanAssign(queue, 0).ShouldBeFalse();
    }

    [Fact]
    public void ConstraintGuard_ScopesDurationConstraintToQueue()
    {
        var limited = Queue(1);
        var free = Queue(2);
        var constraint = new ConstraintDescriptor
        {
            Kind = ConstraintKind.MaxOutageDuration,
            QueueId = limited.QueueId,
            Duration = Duration.FromHours(1)
        };
        var guard = new ConstraintGuard(Problem(4, [limited, free], constraints: [constraint]));

        guard.Assign(limited, 0);
        guard.Assign(free, 0);

        guard.CanAssign(limited, 1).ShouldBeFalse();
        guard.CanAssign(free, 1).ShouldBeTrue();
    }
}
