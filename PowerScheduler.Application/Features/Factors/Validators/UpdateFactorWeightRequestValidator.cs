using FluentValidation;
using PowerScheduler.Application.Features.Factors.Dtos;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Features.Factors.Validators;

public sealed class UpdateFactorWeightRequestValidator : AbstractValidator<UpdateFactorWeightRequest>
{
    public UpdateFactorWeightRequestValidator()
    {
        RuleFor(x => x.Weight)
            .Must(weight => !double.IsNaN(weight))
            .InclusiveBetween(FactorWeight.MinValue, FactorWeight.MaxValue);
    }
}
