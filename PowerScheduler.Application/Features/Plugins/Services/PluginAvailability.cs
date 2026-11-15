namespace PowerScheduler.Application.Features.Plugins.Services;

public sealed class PluginAvailability
{
    public static readonly PluginAvailability AllEnabled = new()
    {
        DisabledFactorKeys = new HashSet<string>(),
        DisabledSolverKeys = new HashSet<string>()
    };

    public required IReadOnlySet<string> DisabledFactorKeys { get; init; }

    public required IReadOnlySet<string> DisabledSolverKeys { get; init; }
}
