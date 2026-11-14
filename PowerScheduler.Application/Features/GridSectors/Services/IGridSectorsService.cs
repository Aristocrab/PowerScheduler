using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.GridSectors.Dtos;

namespace PowerScheduler.Application.Features.GridSectors.Services;

public interface IGridSectorsService
{
    Task<PagedResult<GridSectorResponse>> GetListAsync(
        Guid? regionId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<GridSectorResponse?> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<GridSectorResponse> CreateAsync(CreateGridSectorRequest request, CancellationToken cancellationToken);

    Task<GridSectorResponse?> UpdateAsync(
        Guid id,
        UpdateGridSectorRequest request,
        CancellationToken cancellationToken);

    Task<DeleteResult> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
