using Microsoft.EntityFrameworkCore;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Capacity.Dtos;
using PowerScheduler.Application.Features.Generation.Services;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Features.Capacity.Services;

public sealed class CapacityService : ICapacityService
{
    private readonly AppDbContext _db;
    private readonly IScheduleGenerationService _generation;

    public CapacityService(AppDbContext db, IScheduleGenerationService generation)
    {
        _db = db;
        _generation = generation;
    }

    public async Task<PagedResult<RegionCapacityResponse>> GetListAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = PagingRules.ClampPage(page);
        pageSize = PagingRules.ClampPageSize(pageSize);

        var total = await _db.Regions.CountAsync(cancellationToken);
        var regions = await _db.Regions
            .AsNoTracking()
            .Include(r => r.ConsumerQueues)
            .OrderBy(r => r.Name)
            .Skip(PagingRules.Skip(page, pageSize))
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<RegionCapacityResponse>
        {
            Items = regions.Select(ToResponse).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<RegionCapacityResponse?> UpdateAsync(
        Guid regionId,
        UpdateRegionCapacityRequest request,
        CancellationToken cancellationToken)
    {
        var region = await _db.Regions
            .Include(r => r.ConsumerQueues)
            .FirstOrDefaultAsync(r => r.Id == regionId, cancellationToken);

        if (region is null)
        {
            return null;
        }

        region.SetCapacity(request.CapacityMw);
        await _db.SaveChangesAsync(cancellationToken);

        // Clearing the capacity stops generation; the existing schedules stay as history.
        await _generation.RequestAutomaticAsync(region.Id, cancellationToken);

        return ToResponse(region);
    }

    private static RegionCapacityResponse ToResponse(Region region)
    {
        var totalLoad = region.ConsumerQueues.Sum(q => q.LoadMw);
        return new RegionCapacityResponse
        {
            RegionId = region.Id,
            Name = region.Name,
            Code = region.Code,
            TotalLoadMw = totalLoad,
            CapacityMw = region.CapacityMw,
            DeficitMw = region.CapacityMw is { } capacity ? Math.Max(0m, totalLoad - capacity) : null
        };
    }
}
