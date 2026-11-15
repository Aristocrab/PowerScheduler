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
    /// Adds the regions of <see cref="DefaultRegionCatalog"/> that are missing (matched by code) and returns how
    /// many were added. Regions that already exist are never changed or removed.
    /// </summary>
    Task<int> EnsureDefaultRegionsAsync(CancellationToken cancellationToken);
}
