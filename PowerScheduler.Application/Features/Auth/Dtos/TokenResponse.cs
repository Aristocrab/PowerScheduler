using NodaTime;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Application.Features.Auth.Dtos;

public sealed class TokenResponse
{
    public required string AccessToken { get; init; }

    public required Instant AccessTokenExpiresAt { get; init; }

    public required string RefreshToken { get; init; }

    public required Instant RefreshTokenExpiresAt { get; init; }

    public required string Username { get; init; }

    public required UserRole Role { get; init; }
}
