using Mapster;
using PowerScheduler.Application.Features.ConsumerQueues.Dtos;
using PowerScheduler.Application.Features.ConsumerQueues.Validators;
using PowerScheduler.Application.Features.GridSectors.Dtos;
using PowerScheduler.Application.Features.GridSectors.Validators;
using PowerScheduler.Application.Features.Regions;
using PowerScheduler.Application.Features.Regions.Dtos;
using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Enums;
using Shouldly;

namespace PowerScheduler.Tests.Features;

public sealed class RegionsSliceTests
{
    [Fact]
    public void Region_AdaptsToDetailsResponseWithSectors()
    {
        var region = Region.Create("Kyiv Oblast", "KYIV");
        var sector = region.AddGridSector("North", 10m);

        var response = region.Adapt<RegionDetailsResponse>();

        response.Id.ShouldBe(region.Id);
        response.Code.ShouldBe("kyiv");
        response.GridSectors.Single().Id.ShouldBe(sector.Id);
        response.GridSectors.Single().RegionId.ShouldBe(region.Id);
    }

    [Fact]
    public void ConsumerQueue_AdaptsToResponse()
    {
        var region = Region.Create("Kyiv Oblast", "KYIV");
        var sector = region.AddGridSector("North", 10m);
        var queue = region.AddConsumerQueue(sector.Id, 2, "Hospitals", ConsumerPriority.Critical, 3m);

        var response = queue.Adapt<ConsumerQueueResponse>();

        response.RegionId.ShouldBe(region.Id);
        response.GridSectorId.ShouldBe(sector.Id);
        response.Number.ShouldBe(2);
        response.Priority.ShouldBe(ConsumerPriority.Critical);
    }

    [Fact]
    public void DefaultRegions_AreTheTwentySevenFixedOnes()
    {
        var all = DefaultRegionCatalog.All;

        all.Count.ShouldBe(27);
        all.Select(r => Region.NormalizeCode(r.Code)).Distinct().Count().ShouldBe(27);
        all.Select(r => r.Name).Distinct().Count().ShouldBe(27);
        all.ShouldAllBe(r => r.Code.StartsWith("UA-", StringComparison.Ordinal) && r.Code.Length == 5);
    }

    [Theory]
    [InlineData("UA-32", "Київська область")]
    [InlineData("UA-30", "м. Київ")]
    [InlineData("UA-40", "м. Севастополь")]
    [InlineData("UA-43", "Автономна Республіка Крим")]
    public void DefaultRegions_IncludeTheSpecialOnesWithUkrainianNames(string code, string name)
    {
        DefaultRegionCatalog.All.Single(r => r.Code == code).Name.ShouldBe(name);
    }

    [Fact]
    public void DefaultCapacity_IsLargeEnoughToNeedNoOutages()
    {
        DefaultRegionCatalog.DefaultCapacityMw.ShouldBe(1000m);

        var region = Region.Create("Kyiv Oblast", "UA-32");
        region.SetCapacity(DefaultRegionCatalog.DefaultCapacityMw);

        region.CapacityMw.ShouldBe(1000m);
    }

    [Fact]
    public void DefaultRegions_CanBeCreatedAsRegionsWithoutCapacity()
    {
        foreach (var region in DefaultRegionCatalog.All)
        {
            var created = Region.Create(region.Name, region.Code);

            created.Code.ShouldBe(region.Code.ToLowerInvariant());
            created.CapacityMw.ShouldBeNull();
            created.GridSectors.ShouldBeEmpty();
            created.ConsumerQueues.ShouldBeEmpty();
        }
    }

    [Theory]
    [InlineData("North", 10, true)]
    [InlineData("", 10, false)]
    [InlineData("North", -1, false)]
    public void UpdateGridSectorValidator_ChecksValues(string name, int capacity, bool valid)
    {
        new UpdateGridSectorRequestValidator()
            .Validate(new UpdateGridSectorRequest { Name = name, CapacityMw = capacity })
            .IsValid.ShouldBe(valid);
    }

    [Theory]
    [InlineData("Hospitals", ConsumerPriority.High, 1, true)]
    [InlineData("", ConsumerPriority.High, 1, false)]
    [InlineData("Hospitals", (ConsumerPriority)99, 1, false)]
    [InlineData("Hospitals", ConsumerPriority.High, -1, false)]
    public void UpdateConsumerQueueValidator_ChecksValues(
        string name,
        ConsumerPriority priority,
        int load,
        bool valid)
    {
        new UpdateConsumerQueueRequestValidator()
            .Validate(new UpdateConsumerQueueRequest { Name = name, Priority = priority, LoadMw = load })
            .IsValid.ShouldBe(valid);
    }
}
