using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NodaTime;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Auth.Dtos;
using PowerScheduler.Application.Features.Auth.Interfaces;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Features.Auth.Services;

public sealed class AuthService : IAuthService
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenProvider _tokenProvider;
    private readonly IClock _clock;
    private readonly AuthOptions _options;

    public AuthService(
        AppDbContext db,
        IPasswordHasher passwordHasher,
        ITokenProvider tokenProvider,
        IClock clock,
        IOptions<AuthOptions> options)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _tokenProvider = tokenProvider;
        _clock = clock;
        _options = options.Value;
    }

    public async Task<TokenResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var username = request.Username.Trim().ToLowerInvariant();
        var user = await _db.Users
            .Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.Username == username, cancellationToken);

        if (user is null)
        {
            _passwordHasher.Verify(request.Password, _passwordHasher.Hash("timing-equalizer"));
            return null;
        }

        if (!_passwordHasher.Verify(request.Password, user.PasswordHash) || !user.IsActive)
        {
            return null;
        }

        return await IssueTokensAsync(user, cancellationToken);
    }

    public async Task<TokenResponse?> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        var hash = RefreshTokenGenerator.Hash(request.RefreshToken);
        var user = await _db.Users
            .Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.RefreshTokens.Any(t => t.TokenHash == hash), cancellationToken);

        if (user is null || !user.IsActive)
        {
            return null;
        }

        if (!user.RevokeRefreshToken(hash, _clock.GetCurrentInstant()))
        {
            return null;
        }

        return await IssueTokensAsync(user, cancellationToken);
    }

    private async Task<TokenResponse> IssueTokensAsync(User user, CancellationToken cancellationToken)
    {
        var now = _clock.GetCurrentInstant();
        var refreshToken = RefreshTokenGenerator.Generate();
        var stored = user.IssueRefreshToken(
            RefreshTokenGenerator.Hash(refreshToken),
            now,
            Duration.FromDays(_options.RefreshTokenDays));
        var accessToken = _tokenProvider.CreateAccessToken(user);

        await _db.SaveChangesAsync(cancellationToken);

        return new TokenResponse
        {
            AccessToken = accessToken.Value,
            AccessTokenExpiresAt = accessToken.ExpiresAt,
            RefreshToken = refreshToken,
            RefreshTokenExpiresAt = stored.ExpiresAt,
            Username = user.Username,
            Role = user.Role
        };
    }
}
