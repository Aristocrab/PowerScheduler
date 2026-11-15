using Mapster;
using Microsoft.EntityFrameworkCore;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Calculations.Dtos;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Application.Features.Calculations.Services;

public sealed class CalculationsService : ICalculationsService
{
    private readonly AppDbContext _db;

    public CalculationsService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<CalculationResponse>> GetListAsync(
        Guid? regionId,
        CalculationStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = PagingRules.ClampPage(page);
        pageSize = PagingRules.ClampPageSize(pageSize);

        var query = _db.ScheduleCalculationJobs.AsNoTracking();
        if (regionId is not null)
        {
            query = query.Where(j => j.RegionId == regionId);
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
}
