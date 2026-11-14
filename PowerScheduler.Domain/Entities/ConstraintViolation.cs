using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Domain.Entities;

public sealed class ConstraintViolation : ValueObject
{
    public ConstraintViolation(Guid constraintId, ScheduleConstraintKind kind, string message)
    {
        ConstraintId = constraintId;
        Kind = kind;
        Message = message;
    }

    public Guid ConstraintId { get; }

    public ScheduleConstraintKind Kind { get; }

    public string Message { get; }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return ConstraintId;
        yield return Kind;
        yield return Message;
    }
}
