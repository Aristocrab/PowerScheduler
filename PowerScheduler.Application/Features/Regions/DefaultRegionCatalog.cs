namespace PowerScheduler.Application.Features.Regions;

/// <summary>
/// The fixed set of regions: 24 oblasts, the Autonomous Republic of Crimea and the cities of Kyiv and
/// Sevastopol, identified by their ISO 3166-2:UA code. Regions are created from this list only.
/// </summary>
public static class DefaultRegionCatalog
{
    /// <summary>
    /// The capacity a region starts with, in MW. It is large on purpose: until a moderator sets the real power,
    /// there is no deficit and nothing is switched off.
    /// </summary>
    public const decimal DefaultCapacityMw = 1000m;

    public static IReadOnlyList<DefaultRegion> All { get; } =
    [
        new DefaultRegion("UA-05", "Вінницька область"),
        new DefaultRegion("UA-07", "Волинська область"),
        new DefaultRegion("UA-09", "Луганська область"),
        new DefaultRegion("UA-12", "Дніпропетровська область"),
        new DefaultRegion("UA-14", "Донецька область"),
        new DefaultRegion("UA-18", "Житомирська область"),
        new DefaultRegion("UA-21", "Закарпатська область"),
        new DefaultRegion("UA-23", "Запорізька область"),
        new DefaultRegion("UA-26", "Івано-Франківська область"),
        new DefaultRegion("UA-30", "м. Київ"),
        new DefaultRegion("UA-32", "Київська область"),
        new DefaultRegion("UA-35", "Кіровоградська область"),
        new DefaultRegion("UA-40", "м. Севастополь"),
        new DefaultRegion("UA-43", "Автономна Республіка Крим"),
        new DefaultRegion("UA-46", "Львівська область"),
        new DefaultRegion("UA-48", "Миколаївська область"),
        new DefaultRegion("UA-51", "Одеська область"),
        new DefaultRegion("UA-53", "Полтавська область"),
        new DefaultRegion("UA-56", "Рівненська область"),
        new DefaultRegion("UA-59", "Сумська область"),
        new DefaultRegion("UA-61", "Тернопільська область"),
        new DefaultRegion("UA-63", "Харківська область"),
        new DefaultRegion("UA-65", "Херсонська область"),
        new DefaultRegion("UA-68", "Хмельницька область"),
        new DefaultRegion("UA-71", "Черкаська область"),
        new DefaultRegion("UA-74", "Чернігівська область"),
        new DefaultRegion("UA-77", "Чернівецька область")
    ];
}

public sealed class DefaultRegion
{
    public DefaultRegion(string code, string name)
    {
        Code = code;
        Name = name;
    }

    public string Code { get; }

    public string Name { get; }
}
