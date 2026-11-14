using FluentValidation;
using NodaTime;
using PowerScheduler.Application.Features.Schedules.Dtos;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Application.Features.Schedules.Validators;

public sealed class AddScheduleConstraintRequestValidator : AbstractValidator<AddScheduleConstraintRequest>
{
    public AddScheduleConstraintRequestValidator()
    {
        RuleFor(x => x.Kind).IsInEnum();

        When(x => x.Kind is ScheduleConstraintKind.MaxOutageDuration or ScheduleConstraintKind.MinGapBetweenOutages, () =>
        {
            RuleFor(x => x.DurationLimit)
                .NotNull()
                .Must(limit => limit is null || limit > Duration.Zero)
                .WithMessage("DurationLimit must be positive.");
            RuleFor(x => x.LoadLimitMw).Null();
            RuleFor(x => x.GridSectorId).Null();
        });

        When(x => x.Kind == ScheduleConstraintKind.MaxConcurrentLoad, () =>
        {
            RuleFor(x => x.LoadLimitMw)
                .NotNull()
                .Must(limit => limit is null || limit > 0)
                .WithMessage("LoadLimitMw must be positive.");
            RuleFor(x => x.DurationLimit).Null();
            RuleFor(x => x.QueueId).Null();
        });
    }
}
