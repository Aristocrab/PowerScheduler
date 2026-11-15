namespace PowerScheduler.PluginContract;

public interface IScheduleFactor
{
    string Key { get; }

    /// <summary>
    /// The name in every language of <see cref="PluginLanguages"/> (keys <c>uk</c> and <c>en</c>); both are required.
    /// </summary>
    IReadOnlyDictionary<string, string> DisplayNames { get; }

    double DefaultWeight { get; }

    Task<FactorResult> EvaluateAsync(FactorContext context, CancellationToken cancellationToken);
}
