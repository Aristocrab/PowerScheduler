using Mapster;
using Microsoft.EntityFrameworkCore;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Regions.Dtos;
using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.Domain.Enums;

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

    public async Task<RegionResponse> CreateAsync(CreateRegionRequest request, CancellationToken cancellationToken)
    {
        await EnsureCodeIsUniqueAsync(request.Code, null, cancellationToken);

        var region = Region.Create(request.Name, request.Code);
        _db.Regions.Add(region);
        await _db.SaveChangesAsync(cancellationToken);

        return region.Adapt<RegionResponse>();
    }

    public async Task<RegionResponse?> UpdateAsync(
        Guid id,
        UpdateRegionRequest request,
        CancellationToken cancellationToken)
    {
        var region = await _db.Regions.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (region is null)
        {
            return null;
        }

        await EnsureCodeIsUniqueAsync(request.Code, id, cancellationToken);

        region.Rename(request.Name);
        region.ChangeCode(request.Code);
        await _db.SaveChangesAsync(cancellationToken);

        return region.Adapt<RegionResponse>();
    }

    public async Task<DeleteResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var region = await _db.Regions.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (region is null)
        {
            return DeleteResult.NotFound;
        }

        if (await _db.GridSectors.AnyAsync(s => s.RegionId == id, cancellationToken)
            || await _db.Schedules.AnyAsync(s => s.RegionId == id, cancellationToken))
        {
            return DeleteResult.HasDependents;
        }

        _db.Regions.Remove(region);
        await _db.SaveChangesAsync(cancellationToken);
        return DeleteResult.Deleted;
    }

    private async Task EnsureCodeIsUniqueAsync(string code, Guid? exceptId, CancellationToken cancellationToken)
    {
        var normalized = Region.NormalizeCode(code);
        if (await _db.Regions.AnyAsync(r => r.Code == normalized && r.Id != exceptId, cancellationToken))
        {
            throw new DomainException($"Region code '{normalized}' is already in use.", DomainErrorKind.Conflict);
        }
    }
}
