using PowerScheduler.Domain.Entities.Shared;

namespace PowerScheduler.Domain.Entities;

public sealed class GridSector : Entity
{
    private GridSector()
    {
    }

    public Guid RegionId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public decimal CapacityMw { get; private set; }

    internal static GridSector Create(Guid regionId, string name, decimal capacityMw)
    {
        var sector = new GridSector { RegionId = regionId };
        sector.Rename(name);
        sector.ChangeCapacity(capacityMw);
        return sector;
    }

    internal void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Grid sector name is required.");
        }

        Name = name.Trim();
    }

    internal void ChangeCapacity(decimal capacityMw)
    {
        if (capacityMw < 0)
        {
            throw new DomainException("Grid sector capacity cannot be negative.");
        }

        CapacityMw = capacityMw;
    }
}
