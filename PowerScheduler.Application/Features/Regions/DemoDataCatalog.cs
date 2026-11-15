using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Application.Features.Regions;

/// <summary>
/// Demo data for a region: its own number of consumer queues (3-6), its own queue loads and its own capacity.
/// The plan is derived from the region code alone, so a region always gets the same data.
/// </summary>
public static class DemoDataCatalog
{
    public const decimal SectorCapacityMw = 200m;

    private static readonly (ConsumerPriority Priority, string Kind)[] Kinds =
    [
        (ConsumerPriority.Low, "Промисловість"),
        (ConsumerPriority.Normal, "Житловий сектор"),
        (ConsumerPriority.Normal, "Торгівля й сервіс"),
        (ConsumerPriority.High, "Транспорт і зв’язок"),
        (ConsumerPriority.Critical, "Лікарні та водоканал")
    ];

    public static DemoRegionPlan PlanFor(string regionCode)
    {
        var next = new Generator(regionCode);

        var queueCount = 3 + (int)Math.Floor(next.NextDouble() * 4);
        var queues = new List<DemoQueuePlan>();
        var total = 0m;

        for (var number = 1; number <= queueCount; number++)
        {
            var (priority, kind) = Kinds[(int)Math.Floor(next.NextDouble() * Kinds.Length)];
            var loadMw = HalfMegawatts(6 + (next.NextDouble() * 34));
            total += loadMw;
            queues.Add(new DemoQueuePlan(number, $"{kind} {number}", priority, loadMw));
        }

        // Most regions are short of power (50-90% of their load); a few have enough.
        var supply = next.NextDouble() < 0.15
            ? 1.05 + (next.NextDouble() * 0.2)
            : 0.5 + (next.NextDouble() * 0.4);

        return new DemoRegionPlan(
            queueCount > 4 ? 2 : 1,
            queues,
            HalfMegawatts((double)total * supply));
    }

    /// <summary>
    /// Rounds to the nearest 0.5 MW, halves going up.
    /// </summary>
    private static decimal HalfMegawatts(double value) => (decimal)Math.Floor((value * 2) + 0.5) / 2m;

    /// <summary>
    /// A small deterministic generator (mulberry32) seeded from the region code.
    /// </summary>
    private sealed class Generator
    {
        private uint _state;

        public Generator(string seed)
        {
            _state = 7;
            foreach (var character in seed)
            {
                _state = unchecked((_state * 31) + character);
            }
        }

        public double NextDouble()
        {
            unchecked
            {
                _state += 0x6D2B79F5;
                var t = _state;
                t = (t ^ (t >> 15)) * (t | 1);
                t ^= t + ((t ^ (t >> 7)) * (t | 61));
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }
    }
}

public sealed class DemoRegionPlan
{
    public DemoRegionPlan(int sectorCount, IReadOnlyList<DemoQueuePlan> queues, decimal capacityMw)
    {
        SectorCount = sectorCount;
        Queues = queues;
        CapacityMw = capacityMw;
    }

    public int SectorCount { get; }

    public IReadOnlyList<DemoQueuePlan> Queues { get; }

    public decimal CapacityMw { get; }

    public decimal TotalLoadMw => Queues.Sum(q => q.LoadMw);
}

public sealed class DemoQueuePlan
{
    public DemoQueuePlan(int number, string name, ConsumerPriority priority, decimal loadMw)
    {
        Number = number;
        Name = name;
        Priority = priority;
        LoadMw = loadMw;
    }

    public int Number { get; }

    public string Name { get; }

    public ConsumerPriority Priority { get; }

    public decimal LoadMw { get; }
}
