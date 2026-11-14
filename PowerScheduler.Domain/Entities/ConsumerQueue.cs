using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Domain.Entities;

public sealed class ConsumerQueue : Entity
{
    private ConsumerQueue()
    {
    }

    public Guid RegionId { get; private set; }

    public Guid GridSectorId { get; private set; }

    public int Number { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public ConsumerPriority Priority { get; private set; }

    public decimal LoadMw { get; private set; }

    internal static ConsumerQueue Create(
        Guid regionId,
        Guid gridSectorId,
        int number,
        string name,
        ConsumerPriority priority,
        decimal loadMw)
    {
        if (number < 1)
        {
            throw new DomainException("Queue number must be positive.");
        }

        var queue = new ConsumerQueue
        {
            RegionId = regionId,
            GridSectorId = gridSectorId,
            Number = number
        };
        queue.Update(name, priority, loadMw);
        return queue;
    }

    internal void Update(string name, ConsumerPriority priority, decimal loadMw)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Queue name is required.");
        }

        if (!Enum.IsDefined(priority))
        {
            throw new DomainException("Queue priority is invalid.");
        }

        if (loadMw < 0)
        {
            throw new DomainException("Queue load cannot be negative.");
        }

        Name = name.Trim();
        Priority = priority;
        LoadMw = loadMw;
    }
}
