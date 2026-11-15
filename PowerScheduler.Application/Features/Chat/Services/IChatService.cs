using PowerScheduler.Application.Features.Chat.Dtos;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Application.Features.Chat.Services;

public interface IChatService
{
    Task<ChatStatusResponse> GetStatusAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Answers the conversation as a stream of events. The assistant may use the tools of the caller's role;
    /// <paramref name="role"/> is null for an anonymous visitor.
    /// </summary>
    IAsyncEnumerable<ChatStreamEvent> StreamAsync(
        ChatRequest request,
        UserRole? role,
        string? userName,
        CancellationToken cancellationToken);
}
