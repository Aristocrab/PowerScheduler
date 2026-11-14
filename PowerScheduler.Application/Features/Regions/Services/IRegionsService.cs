using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Regions.Dtos;

namespace PowerScheduler.Application.Features.Regions.Services;

public interface IRegionsService
{
    Task<PagedResult<RegionResponse>> GetListAsync(int page, int pageSize, CancellationToken cancellationToken);

    Task<RegionDetailsResponse?> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<RegionResponse> CreateAsync(CreateRegionRequest request, CancellationToken cancellationToken);

    Task<RegionResponse?> UpdateAsync(Guid id, UpdateRegionRequest request, CancellationToken cancellationToken);

    Task<DeleteResult> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
