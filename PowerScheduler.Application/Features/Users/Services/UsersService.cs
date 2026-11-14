using Mapster;
using Microsoft.EntityFrameworkCore;
using NodaTime;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Auth.Interfaces;
using PowerScheduler.Application.Features.Users.Dtos;
using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Application.Features.Users.Services;

public sealed class UsersService : IUsersService
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IClock _clock;

    public UsersService(AppDbContext db, IPasswordHasher passwordHasher, IClock clock)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _clock = clock;
    }

    public async Task<UserResponse> CreateModeratorAsync(
        CreateUserRequest request,
        CancellationToken cancellationToken)
    {
        var user = User.Create(request.Username, _passwordHasher.Hash(request.Password), UserRole.Moderator);

        _db.Users.Add(user);
        await _db.SaveChangesAsync(cancellationToken);

        return user.Adapt<UserResponse>();
    }

    public async Task<PagedResult<UserResponse>> GetListAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = PagingRules.ClampPage(page);
        pageSize = PagingRules.ClampPageSize(pageSize);

        var total = await _db.Users.CountAsync(cancellationToken);
        var users = await _db.Users
            .AsNoTracking()
            .OrderBy(u => u.Username)
            .Skip(PagingRules.Skip(page, pageSize))
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<UserResponse>
        {
            Items = users.Select(u => u.Adapt<UserResponse>()).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<DeleteResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (user is null)
        {
            return DeleteResult.NotFound;
        }

        if (user.Role == UserRole.Admin
            && !await _db.Users.AnyAsync(
                u => u.Id != id && u.Role == UserRole.Admin && u.IsActive,
                cancellationToken))
        {
            throw new DomainException("The last active admin cannot be deleted.", DomainErrorKind.Conflict);
        }

        _db.Users.Remove(user);
        await _db.SaveChangesAsync(cancellationToken);
        return DeleteResult.Deleted;
    }

    public async Task<bool> EnsureAdminAsync(string username, string password, CancellationToken cancellationToken)
    {
        if (await _db.Users.AnyAsync(u => u.Role == UserRole.Admin, cancellationToken))
        {
            return false;
        }

        _db.Users.Add(User.Create(username, _passwordHasher.Hash(password), UserRole.Admin));
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
