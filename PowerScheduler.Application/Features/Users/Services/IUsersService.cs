using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Users.Dtos;

namespace PowerScheduler.Application.Features.Users.Services;

public interface IUsersService
{
    Task<UserResponse> CreateModeratorAsync(CreateUserRequest request, CancellationToken cancellationToken);

    Task<PagedResult<UserResponse>> GetListAsync(int page, int pageSize, CancellationToken cancellationToken);

    Task<DeleteResult> DeleteAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> EnsureAdminAsync(string username, string password, CancellationToken cancellationToken);
}
