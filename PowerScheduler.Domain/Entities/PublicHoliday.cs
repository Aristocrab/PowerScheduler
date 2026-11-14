using NodaTime;
using PowerScheduler.Domain.Entities.Shared;

namespace PowerScheduler.Domain.Entities;

public sealed class PublicHoliday : Entity
{
    private PublicHoliday()
    {
    }

    public LocalDate Date { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public Guid? RegionId { get; private set; }

    public static PublicHoliday Create(LocalDate date, string name, Guid? regionId)
    {
        var holiday = new PublicHoliday();
        holiday.Update(date, name, regionId);
        return holiday;
    }

    public void Update(LocalDate date, string name, Guid? regionId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Public holiday name is required.");
        }

        if (regionId == Guid.Empty)
        {
            throw new DomainException("Region id is invalid.");
        }

        Date = date;
        Name = name.Trim();
        RegionId = regionId;
    }
}
