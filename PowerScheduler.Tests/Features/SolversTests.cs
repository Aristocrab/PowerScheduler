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
        decimal loadMw = 10m) => new()
    {
        QueueId = Guid.NewGuid(),
        GridSectorId = Guid.Empty,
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
        decimal requiredMw = 0m,
        IReadOnlyList<WeightedFactorScores>? factors = null,
        bool allowCriticalCuts = true) => new()
    {
        RegionId = Guid.NewGuid(),
        RegionCode = "UA-46",
        RegionName = "Львівська область",
        TimeZone = DateTimeZone.Utc,
        CapacityMw = 100m,
        TotalLoadMw = queues.Sum(q => q.LoadMw),
        Period = new Interval(Start, Start + Duration.FromHours(slotCount)),
        Slots = Slots(slotCount),
        Queues = queues,
        Constraints = [],
        FactorScores = factors ?? [],
        RequiredOutageLoadMw = requiredMw,
        AllowCriticalCuts = allowCriticalCuts
    };

    public static TheoryData<IScheduleSolver> Solvers() =>
    [
        new WeightedGreedySolver(),
        new RoundRobinFairnessSolver()
    ];

    private static decimal LoadInSlot(SchedulingProblem problem, SchedulingSolution solution, int slotIndex) =>
        solution.Assignments
            .Where(a => a.SlotIndex == slotIndex)
            .Sum(a => problem.Queues.Single(q => q.QueueId == a.QueueId).LoadMw);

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
        var problem = Problem(2, [], 0m, [Factor(1.0, 1.0, 0.0), Factor(3.0, 0.0, 1.0)]);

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
        var result = SolverSupport.CombinedTolerance(Problem(2, [], 0m, [Factor(1.0, 1.0)]));

        result[0].ShouldBe(1.0);
        result[1].ShouldBe(SolverSupport.NeutralTolerance);
    }

    [Fact]
    public void QueuesByPriority_OrdersLeastImportantFirstThenByNumber()
    {
        var critical = Queue(1, ConsumerPriority.Critical);
        var high = Queue(2, ConsumerPriority.High);
        var lowB = Queue(5, ConsumerPriority.Low);
        var lowA = Queue(3, ConsumerPriority.Low);

        var result = SolverSupport.QueuesByPriority(Problem(1, [critical, high, lowB, lowA]));

        result.Select(q => q.QueueId).ShouldBe([lowA.QueueId, lowB.QueueId, high.QueueId, critical.QueueId]);
    }

    [Theory]
    [MemberData(nameof(Solvers))]
    public async Task Solvers_PlanNothingWhenNoOutageIsRequired(IScheduleSolver solver)
    {
        var problem = Problem(4, [Queue(1), Queue(2)], 0m);

        var solution = await solver.SolveAsync(problem, CancellationToken.None);

        solution.Assignments.ShouldBeEmpty();
        solution.Warnings.ShouldBeEmpty();
    }

    [Theory]
    [MemberData(nameof(Solvers))]
    public async Task Solvers_CoverTheRequiredLoadInEverySlot(IScheduleSolver solver)
    {
        var queues = new[] { Queue(1, loadMw: 10m), Queue(2, loadMw: 10m), Queue(3, loadMw: 10m), Queue(4, loadMw: 10m) };
        var problem = Problem(6, queues, 25m);

        var solution = await solver.SolveAsync(problem, CancellationToken.None);

        for (var slot = 0; slot < 6; slot++)
        {
            LoadInSlot(problem, solution, slot).ShouldBeGreaterThanOrEqualTo(25m);
        }

        solution.Warnings.ShouldBeEmpty();
    }

    [Theory]
    [MemberData(nameof(Solvers))]
    public async Task Solvers_NeverSwitchOffACriticalQueueWhileOthersCanCoverTheLoad(IScheduleSolver solver)
    {
        var critical = Queue(1, ConsumerPriority.Critical, 50m);
        var others = new[] { Queue(2, ConsumerPriority.Low, 10m), Queue(3, ConsumerPriority.High, 10m) };
        var problem = Problem(4, [critical, others[0], others[1]], 15m);

        var solution = await solver.SolveAsync(problem, CancellationToken.None);

        solution.Assignments.ShouldNotContain(a => a.QueueId == critical.QueueId);
    }

    [Theory]
    [MemberData(nameof(Solvers))]
    public async Task Solvers_SwitchOffCriticalQueuesAsALastResort(IScheduleSolver solver)
    {
        var critical = Queue(1, ConsumerPriority.Critical, 50m);
        var small = Queue(2, ConsumerPriority.Low, 10m);
        var problem = Problem(2, [critical, small], 40m);

        var solution = await solver.SolveAsync(problem, CancellationToken.None);

        solution.Assignments.Count(a => a.QueueId == critical.QueueId).ShouldBe(2);
        LoadInSlot(problem, solution, 0).ShouldBeGreaterThanOrEqualTo(40m);
    }

    [Theory]
    [MemberData(nameof(Solvers))]
    public async Task Solvers_WarnWhenEvenEveryQueueCannotCoverTheLoad(IScheduleSolver solver)
    {
        var problem = Problem(3, [Queue(1, loadMw: 5m), Queue(2, loadMw: 5m)], 100m);

        var solution = await solver.SolveAsync(problem, CancellationToken.None);

        solution.Assignments.Count.ShouldBe(6);
        solution.Warnings.Single().ShouldContain("3 slot(s)");
    }

    [Theory]
    [MemberData(nameof(Solvers))]
    public async Task Solvers_HandleEmptyProblems(IScheduleSolver solver)
    {
        (await solver.SolveAsync(Problem(0, [Queue(1)], 10m), CancellationToken.None)).Assignments.ShouldBeEmpty();
        (await solver.SolveAsync(Problem(3, [], 10m), CancellationToken.None)).Assignments.ShouldBeEmpty();
    }

    [Theory]
    [MemberData(nameof(Solvers))]
    public async Task Solvers_AreDeterministic(IScheduleSolver solver)
    {
        var queues = new[] { Queue(1), Queue(2), Queue(3) };
        var problem = Problem(8, queues, 12m, [Factor(1.0, 0.1, 0.9, 0.5, 0.5, 0.2, 0.8, 0.3, 0.7)]);

        var first = await solver.SolveAsync(problem, CancellationToken.None);
        var second = await solver.SolveAsync(problem, CancellationToken.None);

        first.Assignments.Select(a => (a.QueueId, a.SlotIndex))
            .ShouldBe(second.Assignments.Select(a => (a.QueueId, a.SlotIndex)));
    }

    [Theory]
    [MemberData(nameof(Solvers))]
    public async Task Solvers_HonourCancellation(IScheduleSolver solver)
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(
            async () => await solver.SolveAsync(Problem(5, [Queue(1)], 5m), cts.Token));
    }

    [Fact]
    public async Task RoundRobin_SharesOutagesEvenlyBetweenQueues()
    {
        var queues = new[] { Queue(1), Queue(2), Queue(3) };
        var problem = Problem(12, queues, 10m);

        var solution = await new RoundRobinFairnessSolver().SolveAsync(problem, CancellationToken.None);

        var counts = queues.Select(q => solution.Assignments.Count(a => a.QueueId == q.QueueId)).ToList();
        counts.ShouldAllBe(count => count == 4);
    }

    [Fact]
    public async Task WeightedGreedy_ProtectsImportantQueuesWhereOutagesArePoorlyTolerated()
    {
        var low = Queue(1, ConsumerPriority.Low);
        var high = Queue(2, ConsumerPriority.High);
        var problem = Problem(1, [high, low], 10m, [Factor(1.0, 0.0)]);

        var solution = await new WeightedGreedySolver().SolveAsync(problem, CancellationToken.None);

        solution.Assignments.Single().QueueId.ShouldBe(low.QueueId);
    }

    [Fact]
    public async Task WeightedGreedy_SpreadsOutagesFairlyWhereTheyAreWellTolerated()
    {
        var queues = new[] { Queue(1, ConsumerPriority.Low), Queue(2, ConsumerPriority.Normal), Queue(3, ConsumerPriority.High) };
        var problem = Problem(6, queues, 10m, [Factor(1.0, 1, 1, 1, 1, 1, 1)]);

        var solution = await new WeightedGreedySolver().SolveAsync(problem, CancellationToken.None);

        var counts = queues.Select(q => solution.Assignments.Count(a => a.QueueId == q.QueueId)).ToList();
        counts.ShouldAllBe(count => count == 2);
    }

    [Fact]
    public void Problem_AllowsCriticalCutsByDefault()
    {
        Problem(1, []).AllowCriticalCuts.ShouldBeTrue();
    }

    [Theory]
    [MemberData(nameof(Solvers))]
    public async Task Solvers_NeverSwitchOffCriticalQueuesWhenThatIsNotAllowed(IScheduleSolver solver)
    {
        var critical = Queue(1, ConsumerPriority.Critical, 50m);
        var small = Queue(2, ConsumerPriority.Low, 10m);
        var problem = Problem(3, [critical, small], 40m, allowCriticalCuts: false);

        var solution = await solver.SolveAsync(problem, CancellationToken.None);

        solution.Assignments.ShouldNotContain(a => a.QueueId == critical.QueueId);
        solution.Assignments.Count(a => a.QueueId == small.QueueId).ShouldBe(3);
        solution.Warnings.Single().ShouldContain("3 slot(s)");
    }

    [Theory]
    [MemberData(nameof(Solvers))]
    public async Task Solvers_StillCoverTheLoadWithOrdinaryQueuesWhenCriticalCutsAreNotAllowed(IScheduleSolver solver)
    {
        var queues = new[]
        {
            Queue(1, ConsumerPriority.Critical, 50m),
            Queue(2, ConsumerPriority.Low, 20m),
            Queue(3, ConsumerPriority.Normal, 20m)
        };
        var problem = Problem(4, queues, 30m, allowCriticalCuts: false);

        var solution = await solver.SolveAsync(problem, CancellationToken.None);

        for (var slot = 0; slot < 4; slot++)
        {
            LoadInSlot(problem, solution, slot).ShouldBeGreaterThanOrEqualTo(30m);
        }

        solution.Warnings.ShouldBeEmpty();
    }
}
