using FluentValidation;
using Microsoft.EntityFrameworkCore;
using NodaTime;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Calculations.Dtos;
using PowerScheduler.Application.Features.Plugins.Services;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Calculations.Validators;

public sealed class CreateCalculationRequestValidator : AbstractValidator<CreateCalculationRequest>
{
    public static readonly Duration MinSlotLength = Duration.FromMinutes(5);
    public static readonly Duration MaxSlotLength = Duration.FromHours(24);
    public const int MaxOutageSlotsPerQueue = 1000;
    public const int MaxConcurrentQueuesLimit = 1000;

    public CreateCalculationRequestValidator(
        AppDbContext db,
        IEnumerable<IScheduleSolver> solvers,
        IPluginAvailabilityService availability)
    {
        RuleFor(x => x.ScheduleId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .MustAsync((id, cancellationToken) => db.Schedules.AnyAsync(s => s.Id == id, cancellationToken))
            .WithMessage("Schedule does not exist.");

        RuleFor(x => x.SolverKey)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .MaximumLength(PluginKey.MaxLength)
            .Must(key => solvers.Any(s => s.Key == key))
            .WithMessage("Solver is not registered.")
            .MustAsync(async (key, cancellationToken) =>
                !(await availability.GetAsync(cancellationToken)).DisabledSolverKeys.Contains(key))
            .WithMessage("Solver belongs to a disabled plugin.");

        RuleFor(x => x.SlotLength)
            .Must(length => length >= MinSlotLength && length <= MaxSlotLength)
            .WithMessage("Slot length must be between 5 minutes and 24 hours.");

        RuleFor(x => x.OutageSlotsPerQueue).InclusiveBetween(1, MaxOutageSlotsPerQueue);
        RuleFor(x => x.MaxConcurrentQueues).InclusiveBetween(1, MaxConcurrentQueuesLimit);
    }
}
