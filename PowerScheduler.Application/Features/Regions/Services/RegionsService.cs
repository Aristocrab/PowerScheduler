using Mapster;
using Microsoft.EntityFrameworkCore;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Regions.Dtos;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Features.Regions.Services;

public sealed class RegionsService : IRegionsService
{
    private readonly AppDbContext _db;

    public RegionsService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<RegionResponse>> GetListAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = PagingRules.ClampPage(page);
        pageSize = PagingRules.ClampPageSize(pageSize);

        var total = await _db.Regions.CountAsync(cancellationToken);
        var regions = await _db.Regions
            .AsNoTracking()
            .OrderBy(r => r.Name)
            .Skip(PagingRules.Skip(page, pageSize))
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<RegionResponse>
        {
            Items = regions.Select(r => r.Adapt<RegionResponse>()).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<RegionDetailsResponse?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var region = await _db.Regions
            .AsNoTracking()
            .Include(r => r.GridSectors)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        return region?.Adapt<RegionDetailsResponse>();
    }

    public async Task<int> EnsureDefaultRegionsAsync(CancellationToken cancellationToken)
    {
        var existing = await _db.Regions.ToListAsync(cancellationToken);
        var changes = 0;

        foreach (var defaults in DefaultRegionCatalog.All)
        {
            var code = Region.NormalizeCode(defaults.Code);
            var region = existing.FirstOrDefault(r => r.Code == code);
            if (region is null)
            {
                region = Region.Create(defaults.Name, defaults.Code);
                region.SetCapacity(DefaultRegionCatalog.DefaultCapacityMw);
                _db.Regions.Add(region);
                changes++;
            }
            else if (region.CapacityMw is null)
            {
                region.SetCapacity(DefaultRegionCatalog.DefaultCapacityMw);
                changes++;
            }
        }

        if (changes > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }

        return changes;
    }
}
