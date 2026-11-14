namespace PowerScheduler.PluginContract;

public interface IScheduleFactor
{
    string Key { get; }

    string DisplayName { get; }

    double DefaultWeight { get; }

    Task<FactorResult> EvaluateAsync(FactorContext context, CancellationToken cancellationToken);
}
