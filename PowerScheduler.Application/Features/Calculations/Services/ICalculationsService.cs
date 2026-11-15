using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Calculations.Dtos;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Application.Features.Calculations.Services;

/// <summary>
/// Read-only history of schedule generations; runs are created by the system only.
/// </summary>
public interface ICalculationsService
{
    Task<PagedResult<CalculationResponse>> GetListAsync(
        Guid? regionId,
        CalculationStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<CalculationResponse?> GetAsync(Guid id, CancellationToken cancellationToken);
}
