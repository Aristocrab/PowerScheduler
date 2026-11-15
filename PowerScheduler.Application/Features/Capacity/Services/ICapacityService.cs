using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Capacity.Dtos;

namespace PowerScheduler.Application.Features.Capacity.Services;

public interface ICapacityService
{
    Task<PagedResult<RegionCapacityResponse>> GetListAsync(int page, int pageSize, CancellationToken cancellationToken);

    /// <summary>
    /// Sets or clears the capacity of a region and rebuilds its schedules; null when the region does not exist.
    /// </summary>
    Task<RegionCapacityResponse?> UpdateAsync(
        Guid regionId,
        UpdateRegionCapacityRequest request,
        CancellationToken cancellationToken);
}
