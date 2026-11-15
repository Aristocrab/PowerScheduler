using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Regions.Dtos;

namespace PowerScheduler.Application.Features.Regions.Services;

/// <summary>
/// Regions are a fixed set: they are read here and created only by <see cref="EnsureDefaultRegionsAsync"/>.
/// </summary>
public interface IRegionsService
{
    Task<PagedResult<RegionResponse>> GetListAsync(int page, int pageSize, CancellationToken cancellationToken);

    Task<RegionDetailsResponse?> GetAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Adds the regions of <see cref="DefaultRegionCatalog"/> that are missing (matched by code) with the default
    /// capacity, and gives that capacity to existing regions that have none. Regions are never otherwise changed
    /// or removed. Returns how many regions were added or got a capacity.
    /// </summary>
    Task<int> EnsureDefaultRegionsAsync(CancellationToken cancellationToken);
}
