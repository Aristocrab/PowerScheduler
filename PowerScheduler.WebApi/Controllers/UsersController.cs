using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Users.Dtos;
using PowerScheduler.Application.Features.Users.Services;
using PowerScheduler.Domain.Enums;
using PowerScheduler.WebApi.Infrastructure;

namespace PowerScheduler.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = nameof(UserRole.Admin))]
public sealed class UsersController : ControllerBase
{
    private readonly IUsersService _usersService;

    public UsersController(IUsersService usersService)
    {
        _usersService = usersService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<UserResponse>>> GetListAsync(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _usersService.GetListAsync(page, pageSize, cancellationToken));
    }

    [HttpPost]
    public async Task<ActionResult<UserResponse>> CreateModeratorAsync(
        CreateUserRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _usersService.CreateModeratorAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, response);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await _usersService.DeleteAsync(id, cancellationToken);
        return result.ToActionResult(this);
    }
}
