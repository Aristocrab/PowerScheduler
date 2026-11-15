using FluentValidation;
using PowerScheduler.Application.Features.Algorithms.Dtos;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Algorithms.Validators;

public sealed class SelectActiveAlgorithmRequestValidator : AbstractValidator<SelectActiveAlgorithmRequest>
{
    public SelectActiveAlgorithmRequestValidator()
    {
        RuleFor(x => x.Key)
            .Must(PluginKey.IsValid)
            .WithMessage("Algorithm key must be lowercase kebab-case.");
    }
}
