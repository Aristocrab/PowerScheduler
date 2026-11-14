using NodaTime;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Features.Auth.Interfaces;

public interface ITokenProvider
{
    AccessToken CreateAccessToken(User user);
}

public sealed class AccessToken
{
    public required string Value { get; init; }

    public required Instant ExpiresAt { get; init; }
}
