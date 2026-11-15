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
}
