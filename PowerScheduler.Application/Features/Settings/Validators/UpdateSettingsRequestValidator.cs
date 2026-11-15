using FluentValidation;
using PowerScheduler.Application.Features.Settings.Dtos;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Features.Settings.Validators;

public sealed class UpdateSettingsRequestValidator : AbstractValidator<UpdateSettingsRequest>
{
    public const int ApiKeyMaxLength = 500;

    public UpdateSettingsRequestValidator()
    {
        RuleFor(x => x.AiBaseUrl).MaximumLength(SchedulerSettings.UrlMaxLength);
        RuleFor(x => x.AiApiKey).MaximumLength(ApiKeyMaxLength);
    }
}
