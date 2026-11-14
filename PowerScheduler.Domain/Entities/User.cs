using NodaTime;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Domain.Entities;

public sealed class User : Entity
{
    public const int UsernameMinLength = 3;
    public const int UsernameMaxLength = 100;

    private readonly List<RefreshToken> _refreshTokens = [];

    private User()
    {
    }

    public string Username { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;

    public UserRole Role { get; private set; }

    public bool IsActive { get; private set; }

    public IReadOnlyCollection<RefreshToken> RefreshTokens => _refreshTokens;

    public static User Create(string username, string passwordHash, UserRole role)
    {
        var normalized = username?.Trim().ToLowerInvariant() ?? string.Empty;
        if (normalized.Length is < UsernameMinLength or > UsernameMaxLength)
        {
            throw new DomainException(
                $"Username must be between {UsernameMinLength} and {UsernameMaxLength} characters.");
        }

        if (!Enum.IsDefined(role))
        {
            throw new DomainException("User role is invalid.");
        }

        var user = new User
        {
            Username = normalized,
            Role = role,
            IsActive = true
        };
        user.ChangePasswordHash(passwordHash);
        return user;
    }

    public void ChangePasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException("Password hash is required.");
        }

        PasswordHash = passwordHash;
    }

    public void Deactivate(Instant now)
    {
        IsActive = false;
        RevokeAllRefreshTokens(now);
    }

    public void Activate()
    {
        IsActive = true;
    }

    public RefreshToken IssueRefreshToken(string tokenHash, Instant now, Duration lifetime)
    {
        if (!IsActive)
        {
            throw new DomainException("User is inactive.");
        }

        if (lifetime <= Duration.Zero)
        {
            throw new DomainException("Refresh token lifetime must be positive.");
        }

        _refreshTokens.RemoveAll(t => !t.IsActive(now));
        var token = RefreshToken.Create(tokenHash, now + lifetime);
        _refreshTokens.Add(token);
        return token;
    }

    public RefreshToken? FindActiveRefreshToken(string tokenHash, Instant now) =>
        _refreshTokens.FirstOrDefault(t => t.TokenHash == tokenHash && t.IsActive(now));

    public bool RevokeRefreshToken(string tokenHash, Instant now)
    {
        var token = FindActiveRefreshToken(tokenHash, now);
        if (token is null)
        {
            return false;
        }

        token.Revoke(now);
        return true;
    }

    public void RevokeAllRefreshTokens(Instant now)
    {
        foreach (var token in _refreshTokens)
        {
            token.Revoke(now);
        }
    }
}
