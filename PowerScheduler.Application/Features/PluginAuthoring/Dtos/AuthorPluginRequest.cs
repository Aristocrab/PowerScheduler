using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Application.Features.PluginAuthoring.Dtos;

/// <summary>
/// A plugin written as C# source (by the AI in the chat). The system compiles it into a DLL.
/// </summary>
public sealed class AuthorPluginRequest
{
    public const int NameMaxLength = 100;

    public required PluginKind Kind { get; init; }

    public required string NameUk { get; init; }

    public required string NameEn { get; init; }

    public required string Code { get; init; }
}
