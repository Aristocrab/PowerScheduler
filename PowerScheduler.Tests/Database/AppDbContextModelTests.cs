using Microsoft.EntityFrameworkCore;
using NodaTime;
using PowerScheduler.Application.Database;
using PowerScheduler.Domain.Entities;
using Shouldly;

namespace PowerScheduler.Tests.Database;

public sealed class AppDbContextModelTests
{
    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=unused", npgsql => npgsql.UseNodaTime())
            .Options;
        return new AppDbContext(options, SystemClock.Instance);
    }

    [Fact]
    public void Model_MapsAggregateTables()
    {
        using var context = CreateContext();

        context.Model.FindEntityType(typeof(Region))!.GetTableName().ShouldBe("regions");
        context.Model.FindEntityType(typeof(GridSector))!.GetTableName().ShouldBe("grid_sectors");
        context.Model.FindEntityType(typeof(ConsumerQueue))!.GetTableName().ShouldBe("consumer_queues");
    }

    [Fact]
    public void Model_IdsAreNotGeneratedByDatabase()
    {
        using var context = CreateContext();

        foreach (var type in new[] { typeof(Region), typeof(GridSector), typeof(ConsumerQueue) })
        {
            var id = context.Model.FindEntityType(type)!.FindProperty(nameof(Region.Id))!;
            id.ValueGenerated.ShouldBe(Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.Never);
        }
    }

    [Fact]
    public void Model_RegionOwnsSectorsAndQueuesThroughForeignKeys()
    {
        using var context = CreateContext();

        var region = context.Model.FindEntityType(typeof(Region))!;

        region.GetNavigations().Select(n => n.Name)
            .ShouldBe([nameof(Region.GridSectors), nameof(Region.ConsumerQueues)], ignoreOrder: true);
    }
}
