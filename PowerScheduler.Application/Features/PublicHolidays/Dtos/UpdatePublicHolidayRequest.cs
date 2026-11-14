using NodaTime;

namespace PowerScheduler.Application.Features.PublicHolidays.Dtos;

public sealed class UpdatePublicHolidayRequest
{
    public required LocalDate Date { get; init; }

    public required string Name { get; init; }

    public Guid? RegionId { get; init; }
}
