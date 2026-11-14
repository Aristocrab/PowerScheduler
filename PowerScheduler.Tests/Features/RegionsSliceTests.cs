using Mapster;
using PowerScheduler.Application.Features.ConsumerQueues.Dtos;
using PowerScheduler.Application.Features.ConsumerQueues.Validators;
using PowerScheduler.Application.Features.GridSectors.Dtos;
using PowerScheduler.Application.Features.GridSectors.Validators;
using PowerScheduler.Application.Features.Regions.Dtos;
using PowerScheduler.Application.Features.Regions.Validators;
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

    [Theory]
    [InlineData("Kyiv", "KYIV", true)]
    [InlineData("", "KYIV", false)]
    [InlineData("Kyiv", "", false)]
    [InlineData("Kyiv", "bad code", false)]
    public void RegionValidators_CheckNameAndCode(string name, string code, bool valid)
    {
        new CreateRegionRequestValidator()
            .Validate(new CreateRegionRequest { Name = name, Code = code }).IsValid.ShouldBe(valid);
        new UpdateRegionRequestValidator()
            .Validate(new UpdateRegionRequest { Name = name, Code = code }).IsValid.ShouldBe(valid);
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
