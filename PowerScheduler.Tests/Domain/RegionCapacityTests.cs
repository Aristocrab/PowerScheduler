using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Entities.Shared;
using Shouldly;

namespace PowerScheduler.Tests.Domain;

public sealed class RegionCapacityTests
{
    [Fact]
    public void NewRegion_HasNoCapacity()
    {
        Region.Create("Kyiv", "UA-32").CapacityMw.ShouldBeNull();
    }

    [Fact]
    public void SetCapacity_StoresClearsAndAcceptsZero()
    {
        var region = Region.Create("Kyiv", "UA-32");

        region.SetCapacity(120.5m);
        region.CapacityMw.ShouldBe(120.5m);

        region.SetCapacity(0m);
        region.CapacityMw.ShouldBe(0m);

        region.SetCapacity(null);
        region.CapacityMw.ShouldBeNull();
    }

    [Fact]
    public void SetCapacity_RejectsNegativeValues()
    {
        var region = Region.Create("Kyiv", "UA-32");

        Should.Throw<DomainException>(() => region.SetCapacity(-1m));
    }
}
