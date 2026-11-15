using PowerScheduler.Application.Features.Regions;
using PowerScheduler.Domain.Enums;
using Shouldly;

namespace PowerScheduler.Tests.Features;

public sealed class DemoDataTests
{
    [Theory]
    [InlineData("ua-32", 3, 60.0, 32.0)]
    [InlineData("ua-43", 3, 71.5, 61.5)]
    [InlineData("ua-05", 5, 108.0, 74.5)]
    [InlineData("ua-12", 6, 116.0, 87.5)]
    [InlineData("ua-30", 5, 134.0, 89.5)]
    [InlineData("ua-40", 3, 64.0, 40.0)]
    [InlineData("ua-46", 6, 167.5, 102.5)]
    [InlineData("ua-09", 5, 133.0, 140.0)]
    [InlineData("ua-77", 6, 103.0, 127.5)]
    public void Plan_IsTheSameDataThatWasShownDuringDevelopment(
        string code,
        int queues,
        double totalLoad,
        double capacity)
    {
        var plan = DemoDataCatalog.PlanFor(code);

        plan.Queues.Count.ShouldBe(queues);
        plan.TotalLoadMw.ShouldBe((decimal)totalLoad);
        plan.CapacityMw.ShouldBe((decimal)capacity);
    }

    [Fact]
    public void Plan_IsDeterministic()
    {
        var first = DemoDataCatalog.PlanFor("ua-71");
        var second = DemoDataCatalog.PlanFor("ua-71");

        first.Queues.Select(q => (q.Name, q.Priority, q.LoadMw))
            .ShouldBe(second.Queues.Select(q => (q.Name, q.Priority, q.LoadMw)));
        first.CapacityMw.ShouldBe(second.CapacityMw);
    }

    [Fact]
    public void EveryRegionGetsItsOwnQueuesWithinTheAgreedRanges()
    {
        var plans = DefaultRegionCatalog.All
            .Select(r => DemoDataCatalog.PlanFor(r.Code.ToLowerInvariant()))
            .ToList();

        plans.ShouldAllBe(p => p.Queues.Count >= 3 && p.Queues.Count <= 6);
        plans.SelectMany(p => p.Queues).ShouldAllBe(q => q.LoadMw >= 6m && q.LoadMw <= 40m && q.LoadMw % 0.5m == 0m);
        plans.Select(p => p.Queues.Count).Distinct().Count().ShouldBeGreaterThan(1);
        plans.Select(p => p.CapacityMw).Distinct().Count().ShouldBeGreaterThan(20);
        plans.ShouldAllBe(p => p.SectorCount == (p.Queues.Count > 4 ? 2 : 1));
    }

    [Fact]
    public void MostRegionsAreShortOfPowerAndAFewHaveEnough()
    {
        var plans = DefaultRegionCatalog.All
            .Select(r => DemoDataCatalog.PlanFor(r.Code.ToLowerInvariant()))
            .ToList();

        plans.Count(p => p.CapacityMw < p.TotalLoadMw).ShouldBeGreaterThan(20);
        plans.Count(p => p.CapacityMw >= p.TotalLoadMw).ShouldBeGreaterThan(0);
    }

    [Fact]
    public void QueuesAreNumberedFromOneWithTheirKindInTheName()
    {
        var plan = DemoDataCatalog.PlanFor("ua-63");

        plan.Queues.Select(q => q.Number).ShouldBe(Enumerable.Range(1, plan.Queues.Count));
        plan.Queues.ShouldAllBe(q => q.Name.EndsWith(" " + q.Number, StringComparison.Ordinal));
        plan.Queues.Select(q => q.Priority).ShouldAllBe(p => Enum.IsDefined(p));
        plan.Queues.ShouldContain(q => q.Priority != ConsumerPriority.Normal);
    }
}
