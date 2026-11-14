using Mapster;
using Microsoft.EntityFrameworkCore;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.GridSectors.Dtos;
using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Entities.Shared;

namespace PowerScheduler.Application.Features.GridSectors.Services;

public sealed class GridSectorsService : IGridSectorsService
{
    private readonly AppDbContext _db;

    public GridSectorsService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<GridSectorResponse>> GetListAsync(
        Guid? regionId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = PagingRules.ClampPage(page);
        pageSize = PagingRules.ClampPageSize(pageSize);

        var query = _db.GridSectors.AsNoTracking();
        if (regionId is not null)
        {
            query = query.Where(s => s.RegionId == regionId);
        }

        var total = await query.CountAsync(cancellationToken);
        var sectors = await query
            .OrderBy(s => s.Name)
            .Skip(PagingRules.Skip(page, pageSize))
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<GridSectorResponse>
        {
            Items = sectors.Select(s => s.Adapt<GridSectorResponse>()).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<GridSectorResponse?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var sector = await _db.GridSectors
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

        return sector?.Adapt<GridSectorResponse>();
    }

    public async Task<GridSectorResponse> CreateAsync(
        CreateGridSectorRequest request,
        CancellationToken cancellationToken)
    {
        var region = await _db.Regions
            .Include(r => r.GridSectors)
            .FirstOrDefaultAsync(r => r.Id == request.RegionId, cancellationToken)
            ?? throw new DomainException("Region not found.");

        var sector = region.AddGridSector(request.Name, request.CapacityMw);
        await _db.SaveChangesAsync(cancellationToken);

        return sector.Adapt<GridSectorResponse>();
    }

    public async Task<GridSectorResponse?> UpdateAsync(
        Guid id,
        UpdateGridSectorRequest request,
        CancellationToken cancellationToken)
    {
        var region = await FindRegionBySectorAsync(id, cancellationToken);
        if (region is null)
        {
            return null;
        }

        region.UpdateGridSector(id, request.Name, request.CapacityMw);
        await _db.SaveChangesAsync(cancellationToken);

        return region.GridSectors.First(s => s.Id == id).Adapt<GridSectorResponse>();
    }

    public async Task<DeleteResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var region = await FindRegionBySectorAsync(id, cancellationToken);
        if (region is null)
        {
            return DeleteResult.NotFound;
        }

        if (region.ConsumerQueues.Any(q => q.GridSectorId == id)
            || await _db.ScheduleSlots.AnyAsync(s => s.GridSectorId == id, cancellationToken)
            || await _db.ScheduleConstraints.AnyAsync(c => c.GridSectorId == id, cancellationToken))
        {
            return DeleteResult.HasDependents;
        }

        region.RemoveGridSector(id);
        await _db.SaveChangesAsync(cancellationToken);
        return DeleteResult.Deleted;
    }

    private Task<Region?> FindRegionBySectorAsync(Guid sectorId, CancellationToken cancellationToken) =>
        _db.Regions
            .Include(r => r.GridSectors)
            .Include(r => r.ConsumerQueues)
            .FirstOrDefaultAsync(r => r.GridSectors.Any(s => s.Id == sectorId), cancellationToken);
}
