namespace PowerScheduler.Domain.Entities.Shared;

/// <summary>
/// A name in both supported languages (Ukrainian and English); neither may be blank.
/// </summary>
public sealed class LocalizedName : ValueObject
{
    public const int MaxLength = 200;

    private LocalizedName(string uk, string en)
    {
        Uk = uk;
        En = en;
    }

    public string Uk { get; }

    public string En { get; }

    public static LocalizedName Create(string? uk, string? en)
    {
        if (string.IsNullOrWhiteSpace(uk))
        {
            throw new DomainException("The Ukrainian name ('uk') is required.");
        }

        if (string.IsNullOrWhiteSpace(en))
        {
            throw new DomainException("The English name ('en') is required.");
        }

        return new LocalizedName(Truncate(uk.Trim()), Truncate(en.Trim()));
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Uk;
        yield return En;
    }

    private static string Truncate(string value) => value.Length > MaxLength ? value[..MaxLength] : value;
}
