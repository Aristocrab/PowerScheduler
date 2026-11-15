using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Domain.Entities;

public sealed class Region : Entity
{
    private readonly List<GridSector> _gridSectors = [];
    private readonly List<ConsumerQueue> _consumerQueues = [];

    private Region()
    {
    }

    public string Name { get; private set; } = string.Empty;

    public string Code { get; private set; } = string.Empty;

    /// <summary>
    /// Power the region can currently supply, in MW. Schedules are generated only for regions that have it.
    /// </summary>
    public decimal? CapacityMw { get; private set; }

    public IReadOnlyCollection<GridSector> GridSectors => _gridSectors;

    public IReadOnlyCollection<ConsumerQueue> ConsumerQueues => _consumerQueues;

    public static Region Create(string name, string code)
    {
        var region = new Region();
        region.Rename(name);
        region.ChangeCode(code);
        return region;
    }

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Region name is required.");
        }

        Name = name.Trim();
    }

    public void ChangeCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("Region code is required.");
        }

        Code = NormalizeCode(code);
    }

    public void SetCapacity(decimal? capacityMw)
    {
        if (capacityMw is < 0)
        {
            throw new DomainException("Region capacity cannot be negative.");
        }

        CapacityMw = capacityMw;
    }

    public static string NormalizeCode(string code) => code.Trim().ToLowerInvariant();

    public GridSector AddGridSector(string name, decimal capacityMw)
    {
        EnsureSectorNameIsUnique(name, null);
        var sector = GridSector.Create(Id, name, capacityMw);
        _gridSectors.Add(sector);
        return sector;
    }

    public void UpdateGridSector(Guid gridSectorId, string name, decimal capacityMw)
    {
        var sector = GetGridSector(gridSectorId);
        EnsureSectorNameIsUnique(name, gridSectorId);
        sector.Rename(name);
        sector.ChangeCapacity(capacityMw);
    }

    public void RemoveGridSector(Guid gridSectorId)
    {
        var sector = GetGridSector(gridSectorId);
        _consumerQueues.RemoveAll(q => q.GridSectorId == gridSectorId);
        _gridSectors.Remove(sector);
    }

    public ConsumerQueue AddConsumerQueue(
        Guid gridSectorId,
        int number,
        string name,
        ConsumerPriority priority,
        decimal loadMw)
    {
        GetGridSector(gridSectorId);
        if (_consumerQueues.Any(q => q.GridSectorId == gridSectorId && q.Number == number))
        {
            throw new DomainException(
                $"Queue number {number} already exists in this grid sector.",
                DomainErrorKind.Conflict);
        }

        var queue = ConsumerQueue.Create(Id, gridSectorId, number, name, priority, loadMw);
        _consumerQueues.Add(queue);
        return queue;
    }

    public void UpdateConsumerQueue(Guid queueId, string name, ConsumerPriority priority, decimal loadMw)
    {
        var queue = _consumerQueues.FirstOrDefault(q => q.Id == queueId)
            ?? throw new DomainException("Consumer queue not found.");
        queue.Update(name, priority, loadMw);
    }

    public void RemoveConsumerQueue(Guid queueId)
    {
        var queue = _consumerQueues.FirstOrDefault(q => q.Id == queueId)
            ?? throw new DomainException("Consumer queue not found.");
        _consumerQueues.Remove(queue);
    }

    private GridSector GetGridSector(Guid gridSectorId) =>
        _gridSectors.FirstOrDefault(s => s.Id == gridSectorId)
        ?? throw new DomainException("Grid sector not found.");

    private void EnsureSectorNameIsUnique(string name, Guid? exceptId)
    {
        var trimmed = name?.Trim();
        if (_gridSectors.Any(s => s.Id != exceptId
                                  && string.Equals(s.Name, trimmed, StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException(
                $"Grid sector '{trimmed}' already exists in this region.",
                DomainErrorKind.Conflict);
        }
    }
}
