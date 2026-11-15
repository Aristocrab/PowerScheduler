namespace PowerScheduler.Application.Features.Chat.Dtos;

public enum ChatStreamEventKind
{
    /// <summary>
    /// The answer text so far (the whole text, not a delta).
    /// </summary>
    Text = 0,

    /// <summary>
    /// The assistant wants to make changes and waits for the user's confirmation.
    /// </summary>
    Approvals = 1,

    /// <summary>
    /// The answer is complete and valid.
    /// </summary>
    Done = 2,

    Error = 3
}

public sealed class ChatStreamEvent
{
    public required ChatStreamEventKind Kind { get; init; }

    public string? Text { get; init; }

    public IReadOnlyList<string>? FollowUps { get; init; }

    public IReadOnlyList<ChatToolRequest>? ToolRequests { get; init; }

    /// <summary>
    /// For <see cref="ChatStreamEventKind.Error"/>: <c>not-configured</c>, <c>provider-failed</c> or <c>invalid-reply</c>.
    /// </summary>
    public string? ErrorCode { get; init; }
}
