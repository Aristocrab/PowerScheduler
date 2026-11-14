using FluentValidation;
using Microsoft.EntityFrameworkCore;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.ConsumerQueues.Dtos;

namespace PowerScheduler.Application.Features.ConsumerQueues.Validators;

public sealed class CreateConsumerQueueRequestValidator : AbstractValidator<CreateConsumerQueueRequest>
{
    public CreateConsumerQueueRequestValidator(AppDbContext db)
    {
        RuleFor(x => x.GridSectorId)
            .NotEmpty()
            .MustAsync((sectorId, cancellationToken) => db.GridSectors.AnyAsync(s => s.Id == sectorId, cancellationToken))
            .WithMessage("Grid sector does not exist.");
        RuleFor(x => x.Number).GreaterThanOrEqualTo(1);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Priority).IsInEnum();
        RuleFor(x => x.LoadMw).GreaterThanOrEqualTo(0);
    }
}
