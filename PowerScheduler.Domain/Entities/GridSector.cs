using PowerScheduler.Domain.Entities.Shared;

namespace PowerScheduler.Domain.Entities;

public sealed class GridSector : Entity
{
    private GridSector()
    {
    }

    public string Name { get; private set; } = string.Empty;

    public decimal CapacityMw { get; private set; }

    internal static GridSector Create(string name, decimal capacityMw)
    {
        var sector = new GridSector();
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
