using Mapster;
using Microsoft.EntityFrameworkCore;
using NodaTime;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Schedules.Dtos;
using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Application.Features.Schedules.Services;

public sealed class SchedulesService : ISchedulesService
{
    private readonly AppDbContext _db;
    private readonly IClock _clock;

    public SchedulesService(AppDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<PagedResult<ScheduleResponse>> GetListAsync(
        Guid? regionId,
        ScheduleStatus? status,
        bool includeDrafts,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = PagingRules.ClampPage(page);
        pageSize = PagingRules.ClampPageSize(pageSize);

        var query = _db.Schedules.AsNoTracking();
        if (!includeDrafts)
        {
            query = query.Where(s => s.Status == ScheduleStatus.Published);
        }

        if (regionId is not null)
        {
            query = query.Where(s => s.RegionId == regionId);
        }

        if (status is not null)
        {
            query = query.Where(s => s.Status == status);
        }

        var total = await query.CountAsync(cancellationToken);
        var schedules = await query
            .OrderByDescending(s => s.StartsAt)
            .ThenBy(s => s.Name)
            .Skip(PagingRules.Skip(page, pageSize))
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ScheduleResponse>
        {
            Items = schedules.Select(s => s.Adapt<ScheduleResponse>()).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<ScheduleDetailsResponse?> GetAsync(
        Guid id,
        bool includeDrafts,
        CancellationToken cancellationToken)
    {
        var schedule = await _db.Schedules
            .AsNoTracking()
            .Include(s => s.Slots)
            .Include(s => s.Constraints)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

        if (schedule is null || (!includeDrafts && schedule.Status != ScheduleStatus.Published))
        {
            return null;
        }

        return schedule.Adapt<ScheduleDetailsResponse>();
    }

    public async Task<ScheduleResponse> CreateAsync(CreateScheduleRequest request, CancellationToken cancellationToken)
    {
        var schedule = Schedule.Create(request.RegionId, request.Name, request.StartsAt, request.EndsAt);

        _db.Schedules.Add(schedule);
        await _db.SaveChangesAsync(cancellationToken);

        return schedule.Adapt<ScheduleResponse>();
    }

    public async Task<ScheduleResponse?> RenameAsync(
        Guid id,
        UpdateScheduleRequest request,
        CancellationToken cancellationToken)
    {
        var schedule = await _db.Schedules.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (schedule is null)
        {
            return null;
        }

        schedule.Rename(request.Name);
        await _db.SaveChangesAsync(cancellationToken);

        return schedule.Adapt<ScheduleResponse>();
    }

    public async Task<DeleteResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var schedule = await _db.Schedules.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (schedule is null)
        {
            return DeleteResult.NotFound;
        }

        _db.Schedules.Remove(schedule);
        await _db.SaveChangesAsync(cancellationToken);
        return DeleteResult.Deleted;
    }

    public async Task<ScheduleDetailsResponse?> PublishAsync(Guid id, CancellationToken cancellationToken)
    {
        var schedule = await LoadAsync(id, cancellationToken);
        if (schedule is null)
        {
            return null;
        }

        schedule.Publish(_clock.GetCurrentInstant());
        await _db.SaveChangesAsync(cancellationToken);

        return schedule.Adapt<ScheduleDetailsResponse>();
    }

    public async Task<ScheduleSlotResponse?> AddSlotAsync(
        Guid scheduleId,
        AddScheduleSlotRequest request,
        CancellationToken cancellationToken)
    {
        var schedule = await LoadAsync(scheduleId, cancellationToken);
        if (schedule is null)
        {
            return null;
        }

        var queue = await _db.ConsumerQueues
            .AsNoTracking()
            .FirstOrDefaultAsync(
                q => q.Id == request.QueueId && q.RegionId == schedule.RegionId,
                cancellationToken)
            ?? throw new DomainException("The queue does not belong to the region of this schedule.");

        var slot = schedule.AddSlot(queue.Id, queue.GridSectorId, request.StartsAt, request.EndsAt, queue.LoadMw);
        await _db.SaveChangesAsync(cancellationToken);

        return slot.Adapt<ScheduleSlotResponse>();
    }

    public async Task<DeleteResult> RemoveSlotAsync(
        Guid scheduleId,
        Guid slotId,
        CancellationToken cancellationToken)
    {
        var schedule = await LoadAsync(scheduleId, cancellationToken);
        if (schedule is null || schedule.Slots.All(s => s.Id != slotId))
        {
            return DeleteResult.NotFound;
        }

        schedule.RemoveSlot(slotId);
        await _db.SaveChangesAsync(cancellationToken);
        return DeleteResult.Deleted;
    }

    public async Task<ScheduleConstraintResponse?> AddConstraintAsync(
        Guid scheduleId,
        AddScheduleConstraintRequest request,
        CancellationToken cancellationToken)
    {
        var schedule = await LoadAsync(scheduleId, cancellationToken);
        if (schedule is null)
        {
            return null;
        }

        if (request.QueueId is not null
            && !await _db.ConsumerQueues.AnyAsync(
                q => q.Id == request.QueueId && q.RegionId == schedule.RegionId,
                cancellationToken))
        {
            throw new DomainException("The queue does not belong to the region of this schedule.");
        }

        if (request.GridSectorId is not null
            && !await _db.GridSectors.AnyAsync(
                s => s.Id == request.GridSectorId && s.RegionId == schedule.RegionId,
                cancellationToken))
        {
            throw new DomainException("The grid sector does not belong to the region of this schedule.");
        }

        var constraint = schedule.AddConstraint(
            request.Kind,
            request.QueueId,
            request.GridSectorId,
            request.DurationLimit,
            request.LoadLimitMw);
        await _db.SaveChangesAsync(cancellationToken);

        return constraint.Adapt<ScheduleConstraintResponse>();
    }

    public async Task<DeleteResult> RemoveConstraintAsync(
        Guid scheduleId,
        Guid constraintId,
        CancellationToken cancellationToken)
    {
        var schedule = await LoadAsync(scheduleId, cancellationToken);
        if (schedule is null || schedule.Constraints.All(c => c.Id != constraintId))
        {
            return DeleteResult.NotFound;
        }

        schedule.RemoveConstraint(constraintId);
        await _db.SaveChangesAsync(cancellationToken);
        return DeleteResult.Deleted;
    }

    private Task<Schedule?> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        _db.Schedules
            .Include(s => s.Slots)
            .Include(s => s.Constraints)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
}
