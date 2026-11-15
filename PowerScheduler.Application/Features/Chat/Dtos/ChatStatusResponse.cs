namespace PowerScheduler.Application.Features.Chat.Dtos;

public sealed class ChatStatusResponse
{
    /// <summary>
    /// Whether the AI connection (URL, key and model) is configured; the chat is hidden otherwise.
    /// </summary>
    public required bool Available { get; init; }
}
