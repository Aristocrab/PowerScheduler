using NodaTime;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Application.Features.Users.Dtos;

public sealed class UserResponse
{
    public required Guid Id { get; init; }

    public required string Username { get; init; }

    public required UserRole Role { get; init; }

    public required bool IsActive { get; init; }

    public required Instant CreatedAt { get; init; }
}
