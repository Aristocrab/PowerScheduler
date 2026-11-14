using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.ConsumerQueues.Dtos;

namespace PowerScheduler.Application.Features.ConsumerQueues.Services;

public interface IConsumerQueuesService
{
    Task<PagedResult<ConsumerQueueResponse>> GetListAsync(
        Guid? regionId,
        Guid? gridSectorId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<ConsumerQueueResponse?> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<ConsumerQueueResponse> CreateAsync(
        CreateConsumerQueueRequest request,
        CancellationToken cancellationToken);

    Task<ConsumerQueueResponse?> UpdateAsync(
        Guid id,
        UpdateConsumerQueueRequest request,
        CancellationToken cancellationToken);

    Task<DeleteResult> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
