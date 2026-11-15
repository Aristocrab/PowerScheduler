using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Overview.Dtos;

namespace PowerScheduler.Application.Features.Overview.Services;

public interface IOverviewService
{
    Task<OverviewResponse> GetOverviewAsync(CancellationToken cancellationToken);

    Task<PagedResult<RegionMapResponse>> GetMapAsync(int page, int pageSize, CancellationToken cancellationToken);

    Task<RegionMapResponse?> GetRegionMapAsync(Guid regionId, CancellationToken cancellationToken);
}
