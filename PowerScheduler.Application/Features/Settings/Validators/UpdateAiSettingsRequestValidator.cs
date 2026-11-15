using FluentValidation;
using PowerScheduler.Application.Features.Settings.Dtos;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Features.Settings.Validators;

public sealed class UpdateAiSettingsRequestValidator : AbstractValidator<UpdateAiSettingsRequest>
{
    public const int ApiKeyMaxLength = 500;

    public UpdateAiSettingsRequestValidator()
    {
        RuleFor(x => x.AiBaseUrl).MaximumLength(SchedulerSettings.UrlMaxLength);
        RuleFor(x => x.AiModel).MaximumLength(SchedulerSettings.ModelMaxLength);
        RuleFor(x => x.AiApiKey).MaximumLength(ApiKeyMaxLength);
    }
}
