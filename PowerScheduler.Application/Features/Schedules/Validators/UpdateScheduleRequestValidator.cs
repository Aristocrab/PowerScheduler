using FluentValidation;
using PowerScheduler.Application.Features.Schedules.Dtos;

namespace PowerScheduler.Application.Features.Schedules.Validators;

public sealed class UpdateScheduleRequestValidator : AbstractValidator<UpdateScheduleRequest>
{
    public UpdateScheduleRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
    }
}
