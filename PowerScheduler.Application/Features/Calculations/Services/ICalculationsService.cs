using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Calculations.Dtos;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Application.Features.Calculations.Services;

public interface ICalculationsService
{
    Task<PagedResult<CalculationResponse>> GetListAsync(
        Guid? scheduleId,
        CalculationStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<CalculationResponse?> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<CalculationResponse> CreateAsync(CreateCalculationRequest request, CancellationToken cancellationToken);

    Task<PagedResult<SolverResponse>> GetSolversAsync(int page, int pageSize, CancellationToken cancellationToken);
}
