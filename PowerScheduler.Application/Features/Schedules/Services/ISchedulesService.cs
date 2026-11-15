using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Schedules.Dtos;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Application.Features.Schedules.Services;

/// <summary>
/// Read-only access to generated schedules; schedules are created and rebuilt by the generator only.
/// </summary>
public interface ISchedulesService
{
    Task<PagedResult<ScheduleResponse>> GetListAsync(
        Guid? regionId,
        ScheduleStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<ScheduleDetailsResponse?> GetAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Asks the generator to (re)build the schedules of every region that has a capacity: the same request the
    /// system makes every day. Returns how many runs were queued.
    /// </summary>
    Task<int> GenerateAsync(CancellationToken cancellationToken);
}
