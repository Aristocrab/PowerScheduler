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

    [Description("2 or 3 short questions (under 60 characters) the user is likely to ask next, in the same language, answerable with the available tools and based on the answer just given. Empty only when the reply itself asks the user for something.")]
    public required IReadOnlyList<string> FollowUps { get; init; }
}
