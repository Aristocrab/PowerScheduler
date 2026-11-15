using NodaTime;
using PowerScheduler.PluginContract;
using Shouldly;

namespace PowerScheduler.Tests.PluginContract;

public sealed class PluginContractTests
{
    private static Dictionary<string, string> Names(string name) => new()
    {
        [PluginLanguages.Ukrainian] = name,
        [PluginLanguages.English] = name
    };

    [Theory]
    [InlineData("weather", true)]
    [InlineData("round-robin-fairness", true)]
    [InlineData("night-hours-2", true)]
    [InlineData("", false)]
    [InlineData("Weather", false)]
    [InlineData("round_robin", false)]
    [InlineData("-weather", false)]
    [InlineData("weather-", false)]
    [InlineData("a--b", false)]
    [InlineData("has space", false)]
    public void PluginKey_AcceptsOnlyLowercaseKebabCase(string key, bool expected)
    {
        PluginKey.IsValid(key).ShouldBe(expected);
    }

    [Fact]
    public void PluginKey_RejectsNullAndTooLongKeys()
    {
        PluginKey.IsValid(null).ShouldBeFalse();
        PluginKey.IsValid(new string('a', PluginKey.MaxLength + 1)).ShouldBeFalse();
        PluginKey.IsValid(new string('a', PluginKey.MaxLength)).ShouldBeTrue();
    }

    [Fact]
    public async Task FactorAndSolver_CanBeImplementedAgainstContract()
    {
        var start = Instant.FromUtc(2026, 1, 1, 0, 0);
        var slots = new List<SlotDescriptor>
        {
            new() { Index = 0, Interval = new Interval(start, start + Duration.FromHours(2)) },
            new() { Index = 1, Interval = new Interval(start + Duration.FromHours(2), start + Duration.FromHours(4)) }
        };
        var period = new Interval(start, start + Duration.FromHours(4));
        var queueId = Guid.NewGuid();

        IScheduleFactor factor = new ConstantFactor();
        var result = await factor.EvaluateAsync(
            new FactorContext
            {
                RegionId = Guid.NewGuid(),
                RegionCode = "kyiv",
                TimeZone = DateTimeZone.Utc,
                Period = period,
                Slots = slots
            },
            CancellationToken.None);

        IScheduleSolver solver = new FirstSlotSolver();
        var solution = await solver.SolveAsync(
            new SchedulingProblem
            {
                RegionId = Guid.NewGuid(),
                RegionCode = "UA-30",
                RegionName = "м. Київ",
                TimeZone = DateTimeZone.Utc,
                CapacityMw = 10m,
                TotalLoadMw = 1m,
                Period = period,
                Slots = slots,
                Queues =
                [
                    new QueueDescriptor
                    {
                        QueueId = queueId,
                        GridSectorId = Guid.NewGuid(),
                        Number = 1,
                        PriorityLevel = 1,
                        LoadMw = 1m
                    }
                ],
                Constraints = [],
                FactorScores =
                [
                    new WeightedFactorScores
                    {
                        FactorKey = factor.Key,
                        Weight = factor.DefaultWeight,
                        Scores = result.Scores
                    }
                ]
            },
            CancellationToken.None);

        result.Scores.Count.ShouldBe(2);
        solution.Assignments.Single().QueueId.ShouldBe(queueId);
        solution.Warnings.ShouldBeEmpty();
    }

    private sealed class ConstantFactor : IScheduleFactor
    {
        public string Key => "constant";

        public IReadOnlyDictionary<string, string> DisplayNames { get; } = Names("Constant");

        public double DefaultWeight => 1.0;

        public Task<FactorResult> EvaluateAsync(FactorContext context, CancellationToken cancellationToken) =>
            Task.FromResult(new FactorResult
            {
                FactorKey = Key,
                Scores = context.Slots.Select(s => new SlotScore { SlotIndex = s.Index, Tolerance = 0.5 }).ToList()
            });
    }

    private sealed class FirstSlotSolver : IScheduleSolver
    {
        public string Key => "first-slot";

        public IReadOnlyDictionary<string, string> DisplayNames { get; } = Names("First slot");

        public Task<SchedulingSolution> SolveAsync(SchedulingProblem problem, CancellationToken cancellationToken) =>
            Task.FromResult(new SchedulingSolution
            {
                Assignments = problem.Queues
                    .Select(q => new OutageAssignment { QueueId = q.QueueId, SlotIndex = problem.Slots[0].Index })
                    .ToList()
            });
    }
}
