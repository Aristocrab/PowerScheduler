using FluentValidation;
using PowerScheduler.Application.Features.Chat.Dtos;

namespace PowerScheduler.Application.Features.Chat.Validators;

public sealed class ChatRequestValidator : AbstractValidator<ChatRequest>
{
    public const int TextMaxLength = 4000;
    public const int MaxToolRequests = 10;
    private static readonly string[] Languages = ["uk", "en"];

    public ChatRequestValidator()
    {
        RuleFor(x => x.Language).Must(language => Languages.Contains(language)).WithMessage("The language must be 'uk' or 'en'.");
        RuleFor(x => x.Messages).NotEmpty().Must(messages => messages.Count <= ChatRequest.MaxMessages)
            .WithMessage($"A request may hold at most {ChatRequest.MaxMessages} messages.");
        RuleFor(x => x.Messages)
            .Must(messages => messages.Count == 0 || messages[^1].Role == ChatMessageRequest.UserRole)
            .WithMessage("The last message must be from the user.");
        RuleForEach(x => x.Messages).SetValidator(new ChatMessageRequestValidator());
    }
}

public sealed class ChatMessageRequestValidator : AbstractValidator<ChatMessageRequest>
{
    public ChatMessageRequestValidator()
    {
        RuleFor(x => x.Role)
            .Must(role => role is ChatMessageRequest.UserRole or ChatMessageRequest.AssistantRole)
            .WithMessage("The role must be 'user' or 'assistant'.");
        RuleFor(x => x.Text).MaximumLength(ChatRequestValidator.TextMaxLength);
        RuleFor(x => x.ToolRequests).Must(requests => requests is null || requests.Count <= ChatRequestValidator.MaxToolRequests);
        RuleFor(x => x.Decisions).Must(decisions => decisions is null || decisions.Count <= ChatRequestValidator.MaxToolRequests);
        RuleForEach(x => x.ToolRequests).ChildRules(request =>
        {
            request.RuleFor(r => r.Id).NotEmpty().MaximumLength(100);
            request.RuleFor(r => r.Name).NotEmpty().MaximumLength(100);
            request.RuleFor(r => r.Arguments).NotEmpty().MaximumLength(ChatRequestValidator.TextMaxLength);
        });
        RuleForEach(x => x.Decisions).ChildRules(decision => decision.RuleFor(d => d.Id).NotEmpty().MaximumLength(100));
    }
}
