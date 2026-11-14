using FluentValidation;
using Microsoft.EntityFrameworkCore;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Schedules.Dtos;

namespace PowerScheduler.Application.Features.Schedules.Validators;

public sealed class CreateScheduleRequestValidator : AbstractValidator<CreateScheduleRequest>
{
    public const int MaxPeriodDays = 366;

    public CreateScheduleRequestValidator(AppDbContext db)
    {
        RuleFor(x => x.RegionId)
            .NotEmpty()
            .MustAsync((regionId, cancellationToken) => db.Regions.AnyAsync(r => r.Id == regionId, cancellationToken))
            .WithMessage("Region does not exist.");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.EndsAt)
            .GreaterThan(x => x.StartsAt)
            .WithMessage("EndsAt must be after StartsAt.");
        RuleFor(x => x)
            .Must(x => (x.EndsAt - x.StartsAt).TotalDays <= MaxPeriodDays)
            .WithName(nameof(CreateScheduleRequest.EndsAt))
            .WithMessage($"A schedule cannot span more than {MaxPeriodDays} days.")
            .When(x => x.EndsAt > x.StartsAt);
    }
}
