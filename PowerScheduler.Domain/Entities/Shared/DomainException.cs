using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Domain.Entities.Shared;

public sealed class DomainException : Exception
{
    public DomainException(string message, DomainErrorKind kind = DomainErrorKind.Invalid)
        : base(message)
    {
        Kind = kind;
    }

    public DomainErrorKind Kind { get; }
}
