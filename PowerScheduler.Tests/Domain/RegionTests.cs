using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.Domain.Enums;
using Shouldly;

namespace PowerScheduler.Tests.Domain;

public sealed class RegionTests
{
    private static Region NewRegion() => Region.Create("Kyiv Oblast", "KYIV");

    [Fact]
    public void Create_TrimsNameAndLowercasesCode()
    {
        var region = Region.Create("  Kyiv Oblast ", " KYIV ");

        region.Name.ShouldBe("Kyiv Oblast");
        region.Code.ShouldBe("kyiv");
        region.Id.ShouldNotBe(Guid.Empty);
    }

    [Theory]
    [InlineData("", "code")]
    [InlineData(" ", "code")]
    [InlineData("name", "")]
    [InlineData("name", "  ")]
    public void Create_WithBlankValues_Throws(string name, string code)
    {
        Should.Throw<DomainException>(() => Region.Create(name, code));
    }

    [Fact]
    public void AddGridSector_AddsSector()
    {
        var region = NewRegion();

        var sector = region.AddGridSector("North", 120m);

        region.GridSectors.ShouldContain(sector);
        sector.CapacityMw.ShouldBe(120m);
    }

    [Fact]
    public void AddGridSector_DuplicateName_ThrowsConflict()
    {
        var region = NewRegion();
        region.AddGridSector("North", 10m);

        var ex = Should.Throw<DomainException>(() => region.AddGridSector("north", 5m));

        ex.Kind.ShouldBe(DomainErrorKind.Conflict);
    }

    [Fact]
    public void AddGridSector_NegativeCapacity_Throws()
    {
        var region = NewRegion();

        Should.Throw<DomainException>(() => region.AddGridSector("North", -1m));
        region.GridSectors.ShouldBeEmpty();
    }

    [Fact]
    public void UpdateGridSector_ChangesValues()
    {
        var region = NewRegion();
        var sector = region.AddGridSector("North", 10m);

        region.UpdateGridSector(sector.Id, "North-East", 20m);

        sector.Name.ShouldBe("North-East");
        sector.CapacityMw.ShouldBe(20m);
    }

    [Fact]
    public void UpdateGridSector_UnknownId_Throws()
    {
        var region = NewRegion();

        Should.Throw<DomainException>(() => region.UpdateGridSector(Guid.NewGuid(), "X", 1m));
    }

    [Fact]
    public void AddConsumerQueue_AddsQueueToSector()
    {
        var region = NewRegion();
        var sector = region.AddGridSector("North", 10m);

        var queue = region.AddConsumerQueue(sector.Id, 1, "Queue 1", ConsumerPriority.High, 2.5m);

        region.ConsumerQueues.ShouldContain(queue);
        queue.GridSectorId.ShouldBe(sector.Id);
        queue.Priority.ShouldBe(ConsumerPriority.High);
    }

    [Fact]
    public void AddConsumerQueue_UnknownSector_Throws()
    {
        var region = NewRegion();

        Should.Throw<DomainException>(() =>
            region.AddConsumerQueue(Guid.NewGuid(), 1, "Queue 1", ConsumerPriority.Normal, 1m));
    }

    [Fact]
    public void AddConsumerQueue_DuplicateNumberInSector_ThrowsConflict()
    {
        var region = NewRegion();
        var sector = region.AddGridSector("North", 10m);
        region.AddConsumerQueue(sector.Id, 1, "Queue 1", ConsumerPriority.Normal, 1m);

        var ex = Should.Throw<DomainException>(() =>
            region.AddConsumerQueue(sector.Id, 1, "Other", ConsumerPriority.Low, 1m));

        ex.Kind.ShouldBe(DomainErrorKind.Conflict);
    }

    [Fact]
    public void AddConsumerQueue_SameNumberInAnotherSector_IsAllowed()
    {
        var region = NewRegion();
        var north = region.AddGridSector("North", 10m);
        var south = region.AddGridSector("South", 10m);
        region.AddConsumerQueue(north.Id, 1, "Queue 1", ConsumerPriority.Normal, 1m);

        Should.NotThrow(() => region.AddConsumerQueue(south.Id, 1, "Queue 1", ConsumerPriority.Normal, 1m));
    }

    [Theory]
    [InlineData(0, "Queue", 1)]
    [InlineData(1, "", 1)]
    [InlineData(1, "Queue", -1)]
    public void AddConsumerQueue_InvalidValues_Throws(int number, string name, int load)
    {
        var region = NewRegion();
        var sector = region.AddGridSector("North", 10m);

        Should.Throw<DomainException>(() =>
            region.AddConsumerQueue(sector.Id, number, name, ConsumerPriority.Normal, load));
        region.ConsumerQueues.ShouldBeEmpty();
    }

    [Fact]
    public void RemoveGridSector_RemovesItsQueues()
    {
        var region = NewRegion();
        var north = region.AddGridSector("North", 10m);
        var south = region.AddGridSector("South", 10m);
        region.AddConsumerQueue(north.Id, 1, "Queue 1", ConsumerPriority.Normal, 1m);
        region.AddConsumerQueue(south.Id, 1, "Queue 1", ConsumerPriority.Normal, 1m);

        region.RemoveGridSector(north.Id);

        region.GridSectors.Count.ShouldBe(1);
        region.ConsumerQueues.Single().GridSectorId.ShouldBe(south.Id);
    }

    [Fact]
    public void UpdateAndRemoveConsumerQueue_Work()
    {
        var region = NewRegion();
        var sector = region.AddGridSector("North", 10m);
        var queue = region.AddConsumerQueue(sector.Id, 1, "Queue 1", ConsumerPriority.Normal, 1m);

        region.UpdateConsumerQueue(queue.Id, "Hospitals", ConsumerPriority.Critical, 3m);
        queue.Name.ShouldBe("Hospitals");
        queue.Priority.ShouldBe(ConsumerPriority.Critical);

        region.RemoveConsumerQueue(queue.Id);
        region.ConsumerQueues.ShouldBeEmpty();
        Should.Throw<DomainException>(() => region.RemoveConsumerQueue(queue.Id));
    }
}
