using NodaTime;
using PowerScheduler.Domain.Entities.Shared;

namespace PowerScheduler.Domain.Entities;

public sealed class RefreshToken : Entity
{
    private RefreshToken()
    {
    }

    public string TokenHash { get; private set; } = string.Empty;

    public Instant ExpiresAt { get; private set; }

    public Instant? RevokedAt { get; private set; }

    public bool IsActive(Instant now) => RevokedAt is null && ExpiresAt > now;

    internal static RefreshToken Create(string tokenHash, Instant expiresAt)
    {
        if (string.IsNullOrWhiteSpace(tokenHash))
        {
            throw new DomainException("Refresh token hash is required.");
        }

        return new RefreshToken
        {
            TokenHash = tokenHash,
            ExpiresAt = expiresAt
        };
    }

    internal void Revoke(Instant now)
    {
        RevokedAt ??= now;
    }
}
