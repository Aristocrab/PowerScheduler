using FluentValidation;
using PowerScheduler.Application.Features.Settings.Dtos;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Features.Settings.Validators;

public sealed class UpdateGenerationSettingsRequestValidator : AbstractValidator<UpdateGenerationSettingsRequest>
{
    public UpdateGenerationSettingsRequestValidator()
    {
        RuleFor(x => x.HorizonDays)
            .InclusiveBetween(SchedulerSettings.MinHorizonDays, SchedulerSettings.MaxHorizonDays);
        RuleFor(x => x.SlotLengthMinutes)
            .Must(minutes => SchedulerSettings.AllowedSlotLengthsMinutes.Contains(minutes))
            .WithMessage("The slot length must be 15, 30 or 60 minutes.");
    }
}
