using FluentValidation;
using PowerScheduler.Application.Features.Regions.Dtos;

namespace PowerScheduler.Application.Features.Regions.Validators;

public sealed class CreateRegionRequestValidator : AbstractValidator<CreateRegionRequest>
{
    public CreateRegionRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Code)
            .NotEmpty()
            .MaximumLength(50)
            .Matches("^[A-Za-z0-9_-]+$")
            .WithMessage("Code may contain only letters, digits, '_' and '-'.");
    }
}
