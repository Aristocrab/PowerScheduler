namespace PowerScheduler.Application.Features.Auth.Dtos;

public sealed class RefreshTokenRequest
{
    public required string RefreshToken { get; init; }
}
