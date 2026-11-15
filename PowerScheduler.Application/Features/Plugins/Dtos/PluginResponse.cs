using NodaTime;
using PowerScheduler.Application.Common;

namespace PowerScheduler.Application.Features.Plugins.Dtos;

public sealed class PluginResponse
{
    public required Guid Id { get; init; }

    public required string FileName { get; init; }

    public required LocalizedNameResponse Name { get; init; }

    public required string Version { get; init; }

    public required bool Enabled { get; init; }

    public required bool IsBuiltIn { get; init; }

    public required bool Loaded { get; init; }

    public string? LoadError { get; init; }

    public required IReadOnlyList<string> FactorKeys { get; init; }

    public required IReadOnlyList<string> SolverKeys { get; init; }

    public required Instant CreatedAt { get; init; }

    public required Instant UpdatedAt { get; init; }
}
