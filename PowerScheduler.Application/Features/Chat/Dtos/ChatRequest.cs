namespace PowerScheduler.Application.Features.Chat.Dtos;

/// <summary>
/// The whole conversation so far; the server keeps nothing between calls.
/// </summary>
public sealed class ChatRequest
{
    public const int MaxMessages = 20;

    /// <summary>
    /// The language of the interface (<c>uk</c> or <c>en</c>); the assistant answers in it.
    /// </summary>
    public required string Language { get; init; }

    public required IReadOnlyList<ChatMessageRequest> Messages { get; init; }
}

public sealed class ChatMessageRequest
{
    public const string UserRole = "user";
    public const string AssistantRole = "assistant";

    /// <summary>
    /// <c>user</c> or <c>assistant</c>.
    /// </summary>
    public required string Role { get; init; }

    public string? Text { get; init; }

    /// <summary>
    /// For an assistant message: the changes it asked the user to confirm.
    /// </summary>
    public IReadOnlyList<ChatToolRequest>? ToolRequests { get; init; }

    /// <summary>
    /// For a user message: the answers to the confirmations of the previous assistant message.
    /// </summary>
    public IReadOnlyList<ChatDecision>? Decisions { get; init; }
}

/// <summary>
/// A change the assistant wants to make and that waits for the user's confirmation.
/// </summary>
public sealed class ChatToolRequest
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    /// <summary>
    /// The arguments as a JSON object.
    /// </summary>
    public required string Arguments { get; init; }
}

public sealed class ChatDecision
{
    public required string Id { get; init; }

    public required bool Approved { get; init; }
}
