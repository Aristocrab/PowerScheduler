using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Algorithms.Dtos;

namespace PowerScheduler.Application.Features.Algorithms.Services;

public interface IAlgorithmsService
{
    Task<PagedResult<AlgorithmResponse>> GetListAsync(int page, int pageSize, CancellationToken cancellationToken);

    /// <summary>
    /// Makes the algorithm the one that builds the schedules and rebuilds them. Throws a domain exception
    /// when the algorithm does not exist or its plugin is switched off.
    /// </summary>
    Task<AlgorithmResponse> SelectActiveAsync(SelectActiveAlgorithmRequest request, CancellationToken cancellationToken);
}
