using System.Text.Json;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using PowerScheduler.Domain.Entities.Shared;

namespace PowerScheduler.Application.Features.Chat.Services;

/// <summary>
/// Wraps a tool so a refused request (not found, invalid value) reaches the model as an error result it can
/// explain, and so every change that really runs is written to the server log.
/// </summary>
public sealed class GuardedAIFunction : DelegatingAIFunction
{
    private readonly ILogger _logger;
    private readonly string? _auditUser;

    /// <param name="auditUser">Set for changes: who confirmed them; null for read-only tools.</param>
    public GuardedAIFunction(AIFunction inner, ILogger logger, string? auditUser)
        : base(inner)
    {
        _logger = logger;
        _auditUser = auditUser;
    }

    protected override async ValueTask<object?> InvokeCoreAsync(AIFunctionArguments arguments, CancellationToken cancellationToken)
    {
        if (_auditUser is not null)
        {
            _logger.LogInformation(
                "Chat change by {User}: {Tool} {Arguments}",
                _auditUser,
                Name,
                JsonSerializer.Serialize(arguments.ToDictionary(pair => pair.Key, pair => pair.Value)));
        }

        try
        {
            var result = await base.InvokeCoreAsync(arguments, cancellationToken);
            return _auditUser is null
                ? result
                : new
                {
                    result,
                    note = "The change has been applied. Do not call this tool again for this request; tell the user what was changed."
                };
        }
        catch (DomainException exception)
        {
            return new { error = exception.Message };
        }
    }
}
