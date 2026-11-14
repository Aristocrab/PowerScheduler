using PowerScheduler.Domain.Entities.Shared;

namespace PowerScheduler.Domain.Entities;

public sealed class FactorWeight : Entity
{
    public const double MinValue = 0.0;
    public const double MaxValue = 1.0;

    private FactorWeight()
    {
    }

    public Guid FactorId { get; private set; }

    public double Value { get; private set; }

    public bool Enabled { get; private set; }

    internal static FactorWeight Create(Guid factorId, double value)
    {
        var weight = new FactorWeight { FactorId = factorId, Enabled = true };
        weight.Change(value);
        return weight;
    }

    internal void Change(double value)
    {
        if (double.IsNaN(value) || value is < MinValue or > MaxValue)
        {
            throw new DomainException($"Factor weight must be between {MinValue} and {MaxValue}.");
        }

        Value = value;
    }

    internal void SetEnabled(bool enabled)
    {
        Enabled = enabled;
    }
}
