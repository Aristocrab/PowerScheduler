using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using NodaTime;
using NodaTime.Text;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Chat.Dtos;
using PowerScheduler.Application.Features.Chat.Interfaces;
using PowerScheduler.Application.Features.Settings.Interfaces;
using PowerScheduler.Application.Features.Settings;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Application.Features.Chat.Services;

public sealed class ChatService : IChatService
{
    public const int MaxToolCallsInARow = 5;
    public const int MaxOutputTokens = 800;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Per service and model: whether function tools only work with the reasoning switched off.
    /// </summary>
    private static readonly ConcurrentDictionary<string, bool> NoReasoningModels = new();

    private readonly AppDbContext _db;
    private readonly ISecretProtector _secrets;
    private readonly IChatClientFactory _clients;
    private readonly ChatToolsFactory _tools;
    private readonly IClock _clock;
    private readonly ILogger<ChatService> _logger;

    public ChatService(
        AppDbContext db,
        ISecretProtector secrets,
        IChatClientFactory clients,
        ChatToolsFactory tools,
        IClock clock,
        ILogger<ChatService> logger)
    {
        _db = db;
        _secrets = secrets;
        _clients = clients;
        _tools = tools;
        _clock = clock;
        _logger = logger;
    }

    public async Task<ChatStatusResponse> GetStatusAsync(CancellationToken cancellationToken)
    {
        var settings = await _db.GetSettingsAsync(cancellationToken);
        return new ChatStatusResponse { Available = settings.AiConfigured };
    }

    public async IAsyncEnumerable<ChatStreamEvent> StreamAsync(
        ChatRequest request,
        UserRole? role,
        string? userName,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var settings = await _db.GetSettingsAsync(cancellationToken);
        var baseUrl = settings.AiBaseUrl;
        var model = settings.AiModel;
        var apiKey = settings.AiApiKeyProtected is null ? null : _secrets.Unprotect(settings.AiApiKeyProtected);
        if (string.IsNullOrEmpty(baseUrl) || string.IsNullOrEmpty(model) || string.IsNullOrEmpty(apiKey))
        {
            yield return Error("not-configured");
            yield break;
        }

        var tools = _tools.Create(role, userName);
        var messages = BuildMessages(request, role);

        var inner = _clients.Create(baseUrl, apiKey, model);
        var withoutReasoning = await RequiresNoReasoningAsync(inner, $"{baseUrl}|{model}", cancellationToken);

        using var client = inner
            .AsBuilder()
            .UseFunctionInvocation(configure: invoking => invoking.MaximumIterationsPerRequest = MaxToolCallsInARow)
            .Build();

        var options = new ChatOptions
        {
            Tools = [.. tools],
            MaxOutputTokens = MaxOutputTokens,
            ResponseFormat = ChatResponseFormat.ForJsonSchema<ChatReply>(JsonOptions),
            Reasoning = withoutReasoning ? new ReasoningOptions { Effort = ReasoningEffort.None } : null
        };

        var json = new StringBuilder();
        var approvals = new List<ChatToolRequest>();
        var lastText = string.Empty;

        var enumerator = client.GetStreamingResponseAsync(messages, options, cancellationToken)
            .GetAsyncEnumerator(cancellationToken);
        try
        {
            while (true)
            {
                ChatResponseUpdate? update = null;
                var failed = false;
                Exception? lastFailure = null;
                try
                {
                    if (!await enumerator.MoveNextAsync())
                    {
                        break;
                    }

                    update = enumerator.Current;
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    lastFailure = exception;
                    failed = true;
                }

                if (failed || update is null)
                {
                    _logger.LogWarning(lastFailure, "The AI service failed while answering a chat message");
                    yield return Error("provider-failed");
                    yield break;
                }

                foreach (var content in update.Contents)
                {
                    if (content is TextContent text)
                    {
                        json.Append(text.Text);
                    }
                    else if (content is ToolApprovalRequestContent approval && approval.ToolCall is FunctionCallContent call)
                    {
                        approvals.Add(new ChatToolRequest
                        {
                            Id = approval.RequestId,
                            Name = call.Name,
                            Arguments = JsonSerializer.Serialize(call.Arguments ?? new Dictionary<string, object?>(), JsonOptions)
                        });
                    }
                }

                var partial = PartialJsonText.Extract(json.ToString());
                if (partial is not null && partial != lastText)
                {
                    lastText = partial;
                    yield return new ChatStreamEvent { Kind = ChatStreamEventKind.Text, Text = partial };
                }
            }

        }
        finally
        {
            await enumerator.DisposeAsync();
        }

        if (approvals.Count > 0)
        {
            yield return new ChatStreamEvent { Kind = ChatStreamEventKind.Approvals, Text = lastText, ToolRequests = approvals };
            yield break;
        }

        var reply = ParseReply(json.ToString());
        if (reply is null)
        {
            yield return Error("invalid-reply");
            yield break;
        }

        yield return new ChatStreamEvent
        {
            Kind = ChatStreamEventKind.Done,
            Text = reply.Text,
            FollowUps = [.. reply.FollowUps.Where(item => !string.IsNullOrWhiteSpace(item)).Take(ChatReply.MaxFollowUps)]
        };
    }

    /// <summary>
    /// The model's final answer must be a JSON object of <see cref="ChatReply"/> with a non-empty text.
    /// </summary>
    private static ChatReply? ParseReply(string json)
    {
        try
        {
            var reply = JsonSerializer.Deserialize<ChatReply>(json, JsonOptions);
            return reply is null || string.IsNullOrWhiteSpace(reply.Text) ? null : reply;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Reasoning models refuse function tools unless their reasoning is switched off, while other models refuse
    /// the reasoning setting. A tiny probe finds out which kind the model is, once per model and process; it
    /// has to happen before the real request because a failure there could come after a confirmed change ran.
    /// </summary>
    private async Task<bool> RequiresNoReasoningAsync(IChatClient client, string key, CancellationToken cancellationToken)
    {
        if (NoReasoningModels.TryGetValue(key, out var known))
        {
            return known;
        }

        var probeOptions = new ChatOptions
        {
            Tools = [AIFunctionFactory.Create(() => "ok", "ping", "Does nothing.")],
            MaxOutputTokens = 16
        };

        bool required;
        try
        {
            await client.GetResponseAsync("ping", probeOptions, cancellationToken);
            required = false;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            required = exception.Message.Contains("reasoning_effort", StringComparison.Ordinal);
            if (!required)
            {
                // Some other failure: not cached, and the real request reports it.
                return false;
            }
        }

        NoReasoningModels[key] = required;
        return required;
    }

    private static ChatStreamEvent Error(string code) => new() { Kind = ChatStreamEventKind.Error, ErrorCode = code };

    private List<ChatMessage> BuildMessages(ChatRequest request, UserRole? role)
    {
        var messages = new List<ChatMessage> { new(ChatRole.System, SystemPrompt(request.Language, role)) };
        var pending = new Dictionary<string, ToolApprovalRequestContent>();

        foreach (var message in request.Messages)
        {
            if (message.Role == ChatMessageRequest.AssistantRole)
            {
                var contents = new List<AIContent>();
                if (!string.IsNullOrWhiteSpace(message.Text))
                {
                    contents.Add(new TextContent(message.Text));
                }

                foreach (var toolRequest in message.ToolRequests ?? [])
                {
                    var arguments = ParseArguments(toolRequest.Arguments);
                    var approval = new ToolApprovalRequestContent(toolRequest.Id, new FunctionCallContent(toolRequest.Id, toolRequest.Name, arguments));
                    pending[toolRequest.Id] = approval;
                    contents.Add(approval);
                }

                if (contents.Count > 0)
                {
                    messages.Add(new ChatMessage(ChatRole.Assistant, contents));
                }

                continue;
            }

            var userContents = new List<AIContent>();
            foreach (var decision in message.Decisions ?? [])
            {
                if (pending.TryGetValue(decision.Id, out var approval))
                {
                    userContents.Add(approval.CreateResponse(decision.Approved));
                }
            }

            if (!string.IsNullOrWhiteSpace(message.Text))
            {
                userContents.Add(new TextContent(message.Text));
            }

            if (userContents.Count > 0)
            {
                messages.Add(new ChatMessage(ChatRole.User, userContents));
            }
        }

        return messages;
    }

    private static Dictionary<string, object?> ParseArguments(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, object?>>(json, JsonOptions) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private string SystemPrompt(string language, UserRole? role)
    {
        var now = _clock.GetCurrentInstant().InZone(DateTimeZoneProviders.Tzdb["Europe/Kyiv"]).LocalDateTime;
        var who = role switch
        {
            UserRole.Admin => "an administrator, who may read everything and make every change the tools allow, and who can ask you to write a new plugin: a factor, an algorithm or a dashboard widget, with its settings if it needs them (call get_plugin_authoring_guide first, then check_plugin_code, then create_plugin)",
            UserRole.Moderator => "a moderator, who may read everything and change factors, weights, the active algorithm, capacity and generation settings",
            _ => "an anonymous visitor, who may only ask about power outages"
        };

        return $"""
            You are the assistant of PowerScheduler, a system that builds power supply outage schedules for the regions of Ukraine.
            You are talking to {who}.
            Answer in {(language == "en" ? "English" : "Ukrainian")}. The current time in Kyiv is {LocalDateTimePattern.CreateWithInvariantCulture("yyyy-MM-dd HH:mm").Format(now)}; all times you show are Kyiv time.
            Use only the tools for facts. Never invent data. If a tool returns nothing or an error, say so plainly.
            Do not offer anything the tools cannot do. You cannot change the AI connection or the user accounts; if asked, say it is done on the Settings or Users page.
            A change is made by calling its tool; the system asks the user to confirm it, so do not ask for confirmation yourself and do not claim a change is done before the tool result says so.
            Keep answers short. Put the answer in "text" (simple Markdown is fine).
            Always fill "followUps" with 2 or 3 short questions (under 60 characters, written as the user would type them) that the user is likely to ask next and that you can answer with your tools. Base them on the answer you just gave, for example a region or a queue it mentioned. Do this after every answer, also when the answer is "no data"; leave "followUps" empty only when you ask the user for a confirmation or an input.
            """;
    }
}
