using FluentValidation;
using PowerScheduler.Application.Features.Settings.Dtos;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Features.Settings.Validators;

public sealed class ListAiModelsRequestValidator : AbstractValidator<ListAiModelsRequest>
{
    public ListAiModelsRequestValidator()
    {
        RuleFor(x => x.AiBaseUrl).MaximumLength(SchedulerSettings.UrlMaxLength);
        RuleFor(x => x.AiApiKey).MaximumLength(UpdateAiSettingsRequestValidator.ApiKeyMaxLength);
    }
}
