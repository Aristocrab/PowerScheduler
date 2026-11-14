using FluentValidation;
using PowerScheduler.Application.Features.ConsumerQueues.Dtos;

namespace PowerScheduler.Application.Features.ConsumerQueues.Validators;

public sealed class UpdateConsumerQueueRequestValidator : AbstractValidator<UpdateConsumerQueueRequest>
{
    public UpdateConsumerQueueRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Priority).IsInEnum();
        RuleFor(x => x.LoadMw).GreaterThanOrEqualTo(0);
    }
}
