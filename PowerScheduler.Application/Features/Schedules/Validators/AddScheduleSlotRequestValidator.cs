using FluentValidation;
using PowerScheduler.Application.Features.Schedules.Dtos;

namespace PowerScheduler.Application.Features.Schedules.Validators;

public sealed class AddScheduleSlotRequestValidator : AbstractValidator<AddScheduleSlotRequest>
{
    public AddScheduleSlotRequestValidator()
    {
        RuleFor(x => x.QueueId).NotEmpty();
        RuleFor(x => x.EndsAt)
            .GreaterThan(x => x.StartsAt)
            .WithMessage("EndsAt must be after StartsAt.");
    }
}
