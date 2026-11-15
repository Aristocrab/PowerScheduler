using Mapster;
using Microsoft.EntityFrameworkCore;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Calculations.Dtos;
using PowerScheduler.Application.Features.Calculations.Interfaces;
using PowerScheduler.Application.Features.Plugins.Services;
using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.Domain.Enums;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Calculations.Services;

public sealed class CalculationsService : ICalculationsService
{
    private readonly AppDbContext _db;
    private readonly ICalculationQueue _queue;
    private readonly IEnumerable<IScheduleSolver> _solvers;
    private readonly IPluginAvailabilityService _availability;

    public CalculationsService(
        AppDbContext db,
        ICalculationQueue queue,
        IEnumerable<IScheduleSolver> solvers,
        IPluginAvailabilityService availability)
    {
        _db = db;
        _queue = queue;
        _solvers = solvers;
        _availability = availability;
    }

    public async Task<PagedResult<CalculationResponse>> GetListAsync(
        Guid? scheduleId,
        CalculationStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = PagingRules.ClampPage(page);
        pageSize = PagingRules.ClampPageSize(pageSize);

        var query = _db.ScheduleCalculationJobs.AsNoTracking();
        if (scheduleId is not null)
        {
            query = query.Where(j => j.ScheduleId == scheduleId);
        }

        if (status is not null)
        {
            query = query.Where(j => j.Status == status);
        }

        var total = await query.CountAsync(cancellationToken);
        var jobs = await query
            .OrderByDescending(j => j.CreatedAt)
            .Skip(PagingRules.Skip(page, pageSize))
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<CalculationResponse>
        {
            Items = jobs.Select(j => j.Adapt<CalculationResponse>()).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<CalculationResponse?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var job = await _db.ScheduleCalculationJobs
            .AsNoTracking()
            .FirstOrDefaultAsync(j => j.Id == id, cancellationToken);

        return job?.Adapt<CalculationResponse>();
    }

    public async Task<CalculationResponse> CreateAsync(
        CreateCalculationRequest request,
        CancellationToken cancellationToken)
    {
        var schedule = await _db.Schedules
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == request.ScheduleId, cancellationToken)
            ?? throw new DomainException("Schedule does not exist.");

        if (schedule.Status != ScheduleStatus.Draft)
        {
            throw new DomainException("A published schedule cannot be recalculated.", DomainErrorKind.Conflict);
        }

        var active = await _db.ScheduleCalculationJobs.AnyAsync(
            j => j.ScheduleId == request.ScheduleId
                 && (j.Status == CalculationStatus.Pending || j.Status == CalculationStatus.Running),
            cancellationToken);
        if (active)
        {
            throw new DomainException(
                "A calculation for this schedule is already in progress.",
                DomainErrorKind.Conflict);
        }

        var job = ScheduleCalculationJob.Create(
            request.ScheduleId,
            request.SolverKey,
            request.SlotLength,
            request.OutageSlotsPerQueue,
            request.MaxConcurrentQueues);

        _db.ScheduleCalculationJobs.Add(job);
        await _db.SaveChangesAsync(cancellationToken);
        await _queue.EnqueueAsync(job.Id, cancellationToken);

        return job.Adapt<CalculationResponse>();
    }

    public async Task<PagedResult<SolverResponse>> GetSolversAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = PagingRules.ClampPage(page);
        pageSize = PagingRules.ClampPageSize(pageSize);

        var availability = await _availability.GetAsync(cancellationToken);
        var solvers = _solvers
            .OrderBy(s => s.Key, StringComparer.Ordinal)
            .Select(s => new SolverResponse
            {
                Key = s.Key,
                DisplayName = s.DisplayName,
                Enabled = !availability.DisabledSolverKeys.Contains(s.Key)
            })
            .ToList();

        return new PagedResult<SolverResponse>
        {
            Items = solvers.Skip(PagingRules.Skip(page, pageSize)).Take(pageSize).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = solvers.Count
        };
    }
}
