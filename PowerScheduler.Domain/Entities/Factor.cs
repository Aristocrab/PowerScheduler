using System.Text.RegularExpressions;
using PowerScheduler.Domain.Entities.Shared;

namespace PowerScheduler.Domain.Entities;

public sealed partial class Factor : Entity
{
    public const int KeyMaxLength = 100;

    private Factor()
    {
    }

    public string Key { get; private set; } = string.Empty;

    public LocalizedName Name { get; private set; } = null!;

    public FactorWeight Weight { get; private set; } = null!;

    public static Factor Create(string key, LocalizedName name, double defaultWeight)
    {
        if (string.IsNullOrEmpty(key) || key.Length > KeyMaxLength || !KeyPattern().IsMatch(key))
        {
            throw new DomainException("Factor key must be lowercase kebab-case.");
        }

        var factor = new Factor { Key = key };
        factor.Rename(name);
        factor.Weight = FactorWeight.Create(factor.Id, defaultWeight);
        return factor;
    }

    public void Rename(LocalizedName name)
    {
        Name = name ?? throw new DomainException("Factor name is required.");
    }

    public void ChangeWeight(double value)
    {
        Weight.Change(value);
    }

    public void Enable()
    {
        Weight.SetEnabled(true);
    }

    public void Disable()
    {
        Weight.SetEnabled(false);
    }

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex KeyPattern();
}
