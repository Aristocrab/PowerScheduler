using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using PowerScheduler.Application.Features.Chat.Dtos;
using PowerScheduler.Application.Features.Chat.Services;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.WebApi.Controllers;

/// <summary>
/// The AI chat. Open to everyone: anonymous visitors only get outage information, and moderators and admins
/// also get the changes their role allows (the server decides by the token, never the model).
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class ChatController : ControllerBase
{
    public const string RateLimitPolicy = "chat";

    private readonly IChatService _chatService;
    private readonly JsonSerializerOptions _json;

    public ChatController(IChatService chatService, IOptions<Microsoft.AspNetCore.Mvc.JsonOptions> json)
    {
        _chatService = chatService;
        _json = json.Value.JsonSerializerOptions;
    }

    [HttpGet("status")]
    public async Task<ActionResult<ChatStatusResponse>> GetStatusAsync(CancellationToken cancellationToken)
    {
        return Ok(await _chatService.GetStatusAsync(cancellationToken));
    }

    /// <summary>
    /// Streams the answer as server-sent events, one JSON <see cref="ChatStreamEvent"/> per <c>data:</c> line.
    /// </summary>
    [HttpPost("stream")]
    [EnableRateLimiting(RateLimitPolicy)]
    public async Task StreamAsync(ChatRequest request, CancellationToken cancellationToken)
    {
        Response.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers["X-Accel-Buffering"] = "no";

        UserRole? role = User.IsInRole(nameof(UserRole.Admin)) ? UserRole.Admin
            : User.IsInRole(nameof(UserRole.Moderator)) ? UserRole.Moderator
            : null;

        await foreach (var chatEvent in _chatService.StreamAsync(request, role, User.Identity?.Name, cancellationToken))
        {
            await Response.WriteAsync($"data: {JsonSerializer.Serialize(chatEvent, _json)}\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);
        }
    }
}
