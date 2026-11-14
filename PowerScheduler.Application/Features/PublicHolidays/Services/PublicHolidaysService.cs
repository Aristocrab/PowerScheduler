using Mapster;
using Microsoft.EntityFrameworkCore;
using NodaTime;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.PublicHolidays.Dtos;
using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Application.Features.PublicHolidays.Services;

public sealed class PublicHolidaysService : IPublicHolidaysService
{
    private readonly AppDbContext _db;

    public PublicHolidaysService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<PublicHolidayResponse>> GetListAsync(
        LocalDate? from,
        LocalDate? to,
        Guid? regionId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = PagingRules.ClampPage(page);
        pageSize = PagingRules.ClampPageSize(pageSize);

        var query = _db.PublicHolidays.AsNoTracking();
        if (from is not null)
        {
            query = query.Where(h => h.Date >= from);
        }

        if (to is not null)
        {
            query = query.Where(h => h.Date <= to);
        }

        if (regionId is not null)
        {
            query = query.Where(h => h.RegionId == null || h.RegionId == regionId);
        }

        var total = await query.CountAsync(cancellationToken);
        var holidays = await query
            .OrderBy(h => h.Date)
            .ThenBy(h => h.Name)
            .Skip(PagingRules.Skip(page, pageSize))
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<PublicHolidayResponse>
        {
            Items = holidays.Select(h => h.Adapt<PublicHolidayResponse>()).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<PublicHolidayResponse?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var holiday = await _db.PublicHolidays
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == id, cancellationToken);

        return holiday?.Adapt<PublicHolidayResponse>();
    }

    public async Task<PublicHolidayResponse> CreateAsync(
        CreatePublicHolidayRequest request,
        CancellationToken cancellationToken)
    {
        await EnsureUniqueAsync(request.Date, request.RegionId, null, cancellationToken);

        var holiday = PublicHoliday.Create(request.Date, request.Name, request.RegionId);
        _db.PublicHolidays.Add(holiday);
        await _db.SaveChangesAsync(cancellationToken);

        return holiday.Adapt<PublicHolidayResponse>();
    }

    public async Task<PublicHolidayResponse?> UpdateAsync(
        Guid id,
        UpdatePublicHolidayRequest request,
        CancellationToken cancellationToken)
    {
        var holiday = await _db.PublicHolidays.FirstOrDefaultAsync(h => h.Id == id, cancellationToken);
        if (holiday is null)
        {
            return null;
        }

        await EnsureUniqueAsync(request.Date, request.RegionId, id, cancellationToken);

        holiday.Update(request.Date, request.Name, request.RegionId);
        await _db.SaveChangesAsync(cancellationToken);

        return holiday.Adapt<PublicHolidayResponse>();
    }

    public async Task<DeleteResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var holiday = await _db.PublicHolidays.FirstOrDefaultAsync(h => h.Id == id, cancellationToken);
        if (holiday is null)
        {
            return DeleteResult.NotFound;
        }

        _db.PublicHolidays.Remove(holiday);
        await _db.SaveChangesAsync(cancellationToken);
        return DeleteResult.Deleted;
    }

    private async Task EnsureUniqueAsync(
        LocalDate date,
        Guid? regionId,
        Guid? exceptId,
        CancellationToken cancellationToken)
    {
        var exists = await _db.PublicHolidays.AnyAsync(
            h => h.Date == date && h.RegionId == regionId && h.Id != exceptId,
            cancellationToken);

        if (exists)
        {
            throw new DomainException(
                "A public holiday already exists for this date and region.",
                DomainErrorKind.Conflict);
        }
    }
}
