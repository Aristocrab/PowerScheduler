using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Factors.Dtos;

namespace PowerScheduler.Application.Features.Factors.Services;

public interface IFactorsService
{
    Task<PagedResult<FactorResponse>> GetListAsync(int page, int pageSize, CancellationToken cancellationToken);

    Task<FactorResponse?> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<FactorResponse?> UpdateWeightAsync(
        Guid id,
        UpdateFactorWeightRequest request,
        CancellationToken cancellationToken);

    Task<int> SyncRegisteredFactorsAsync(CancellationToken cancellationToken);
}
