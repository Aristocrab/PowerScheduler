using PowerScheduler.Application.Features.Auth.Dtos;

namespace PowerScheduler.Application.Features.Auth.Services;

public interface IAuthService
{
    Task<TokenResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken);

    Task<TokenResponse?> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken);
}
