using FluentValidation;
using PowerScheduler.Application.Features.GridSectors.Dtos;

namespace PowerScheduler.Application.Features.GridSectors.Validators;

public sealed class UpdateGridSectorRequestValidator : AbstractValidator<UpdateGridSectorRequest>
{
    public UpdateGridSectorRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.CapacityMw).GreaterThanOrEqualTo(0);
    }
}
