using FluentValidation;
using PowerScheduler.Application.Features.Capacity.Dtos;

namespace PowerScheduler.Application.Features.Capacity.Validators;

public sealed class UpdateRegionCapacityRequestValidator : AbstractValidator<UpdateRegionCapacityRequest>
{
    public const decimal MaxCapacityMw = 1_000_000m;

    public UpdateRegionCapacityRequestValidator()
    {
        RuleFor(x => x.CapacityMw)
            .InclusiveBetween(0m, MaxCapacityMw)
            .When(x => x.CapacityMw is not null);
    }
}
