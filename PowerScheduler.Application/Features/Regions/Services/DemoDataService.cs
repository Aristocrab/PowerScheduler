using Microsoft.EntityFrameworkCore;
using PowerScheduler.Application.Database;

namespace PowerScheduler.Application.Features.Regions.Services;

public sealed class DemoDataService : IDemoDataService
{
    private readonly AppDbContext _db;

    public DemoDataService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<int> EnsureDemoDataAsync(CancellationToken cancellationToken)
    {
        var regions = await _db.Regions
            .Include(r => r.GridSectors)
            .Include(r => r.ConsumerQueues)
            .Where(r => !r.ConsumerQueues.Any())
            .ToListAsync(cancellationToken);

        foreach (var region in regions)
        {
            var plan = DemoDataCatalog.PlanFor(region.Code);

            var sectors = new List<Guid>();
            for (var sector = 1; sector <= plan.SectorCount; sector++)
            {
                var name = $"Сектор {sector}";
                var existing = region.GridSectors.FirstOrDefault(s => s.Name == name);
                sectors.Add(existing?.Id ?? region.AddGridSector(name, DemoDataCatalog.SectorCapacityMw).Id);
            }

            foreach (var queue in plan.Queues)
            {
                region.AddConsumerQueue(
                    sectors[(queue.Number - 1) % sectors.Count],
                    queue.Number,
                    queue.Name,
                    queue.Priority,
                    queue.LoadMw);
            }

            region.SetCapacity(plan.CapacityMw);
        }

        if (regions.Count > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }

        return regions.Count;
    }
}
