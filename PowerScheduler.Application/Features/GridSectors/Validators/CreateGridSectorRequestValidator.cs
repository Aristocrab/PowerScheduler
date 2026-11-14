using FluentValidation;
using Microsoft.EntityFrameworkCore;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.GridSectors.Dtos;

namespace PowerScheduler.Application.Features.GridSectors.Validators;

public sealed class CreateGridSectorRequestValidator : AbstractValidator<CreateGridSectorRequest>
{
    public CreateGridSectorRequestValidator(AppDbContext db)
    {
        RuleFor(x => x.RegionId)
            .NotEmpty()
            .MustAsync((regionId, cancellationToken) => db.Regions.AnyAsync(r => r.Id == regionId, cancellationToken))
            .WithMessage("Region does not exist.");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.CapacityMw).GreaterThanOrEqualTo(0);
    }
}
