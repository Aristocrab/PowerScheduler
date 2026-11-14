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

    public string DisplayName { get; private set; } = string.Empty;

    public FactorWeight Weight { get; private set; } = null!;

    public static Factor Create(string key, string displayName, double defaultWeight)
    {
        if (string.IsNullOrEmpty(key) || key.Length > KeyMaxLength || !KeyPattern().IsMatch(key))
        {
            throw new DomainException("Factor key must be lowercase kebab-case.");
        }

        var factor = new Factor { Key = key };
        factor.Rename(displayName);
        factor.Weight = FactorWeight.Create(factor.Id, defaultWeight);
        return factor;
    }

    public void Rename(string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new DomainException("Factor display name is required.");
        }

        DisplayName = displayName.Trim();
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
