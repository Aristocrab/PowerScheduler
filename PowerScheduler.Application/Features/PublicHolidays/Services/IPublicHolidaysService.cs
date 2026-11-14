using NodaTime;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.PublicHolidays.Dtos;

namespace PowerScheduler.Application.Features.PublicHolidays.Services;

public interface IPublicHolidaysService
{
    Task<PagedResult<PublicHolidayResponse>> GetListAsync(
        LocalDate? from,
        LocalDate? to,
        Guid? regionId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<PublicHolidayResponse?> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<PublicHolidayResponse> CreateAsync(
        CreatePublicHolidayRequest request,
        CancellationToken cancellationToken);

    Task<PublicHolidayResponse?> UpdateAsync(
        Guid id,
        UpdatePublicHolidayRequest request,
        CancellationToken cancellationToken);

    Task<DeleteResult> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
