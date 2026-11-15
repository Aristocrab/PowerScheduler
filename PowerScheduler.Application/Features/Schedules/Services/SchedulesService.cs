using Mapster;
using Microsoft.EntityFrameworkCore;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Generation.Services;
using PowerScheduler.Application.Features.Schedules.Dtos;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Application.Features.Schedules.Services;

public sealed class SchedulesService : ISchedulesService
{
    private readonly AppDbContext _db;
    private readonly IScheduleGenerationService _generation;

    public SchedulesService(AppDbContext db, IScheduleGenerationService generation)
    {
        _db = db;
        _generation = generation;
    }

    public async Task<PagedResult<ScheduleResponse>> GetListAsync(
        Guid? regionId,
        ScheduleStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = PagingRules.ClampPage(page);
        pageSize = PagingRules.ClampPageSize(pageSize);

        var query = _db.Schedules.AsNoTracking();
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

    public async Task<ScheduleDetailsResponse?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var schedule = await _db.Schedules
            .AsNoTracking()
            .Include(s => s.Slots)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

        return schedule?.Adapt<ScheduleDetailsResponse>();
    }

    public Task<int> GenerateAsync(CancellationToken cancellationToken) =>
        _generation.RequestAsync(null, cancellationToken);
}
