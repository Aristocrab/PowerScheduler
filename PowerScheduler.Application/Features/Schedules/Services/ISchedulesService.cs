using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Schedules.Dtos;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Application.Features.Schedules.Services;

public interface ISchedulesService
{
    Task<PagedResult<ScheduleResponse>> GetListAsync(
        Guid? regionId,
        ScheduleStatus? status,
        bool includeDrafts,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<ScheduleDetailsResponse?> GetAsync(Guid id, bool includeDrafts, CancellationToken cancellationToken);

    Task<ScheduleResponse> CreateAsync(CreateScheduleRequest request, CancellationToken cancellationToken);

    Task<ScheduleResponse?> RenameAsync(Guid id, UpdateScheduleRequest request, CancellationToken cancellationToken);

    Task<DeleteResult> DeleteAsync(Guid id, CancellationToken cancellationToken);

    Task<ScheduleDetailsResponse?> PublishAsync(Guid id, CancellationToken cancellationToken);

    Task<ScheduleSlotResponse?> AddSlotAsync(
        Guid scheduleId,
        AddScheduleSlotRequest request,
        CancellationToken cancellationToken);

    Task<DeleteResult> RemoveSlotAsync(Guid scheduleId, Guid slotId, CancellationToken cancellationToken);

    Task<ScheduleConstraintResponse?> AddConstraintAsync(
        Guid scheduleId,
        AddScheduleConstraintRequest request,
        CancellationToken cancellationToken);

    Task<DeleteResult> RemoveConstraintAsync(
        Guid scheduleId,
        Guid constraintId,
        CancellationToken cancellationToken);
}
