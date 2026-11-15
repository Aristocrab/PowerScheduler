using System.ComponentModel;

namespace PowerScheduler.Application.Features.Chat.Dtos;

/// <summary>
/// The format every final answer of the model must follow (its JSON schema is sent with the request).
/// </summary>
public sealed class ChatReply
{
    public const int MaxFollowUps = 3;

    [Description("The answer for the user in the requested language. Short; simple Markdown (lists, bold) is allowed.")]
    public required string Text { get; init; }

    [Description("Up to 3 short questions the user might ask next, in the same language. May be empty.")]
    public required IReadOnlyList<string> FollowUps { get; init; }
}
