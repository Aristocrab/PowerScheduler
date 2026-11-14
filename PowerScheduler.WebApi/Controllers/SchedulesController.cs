using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Schedules.Dtos;
using PowerScheduler.Application.Features.Schedules.Services;
using PowerScheduler.Domain.Enums;
using PowerScheduler.WebApi.Infrastructure;

namespace PowerScheduler.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class SchedulesController : ControllerBase
{
    private const string ModeratorRoles = nameof(UserRole.Moderator) + "," + nameof(UserRole.Admin);

    private readonly ISchedulesService _schedulesService;

    public SchedulesController(ISchedulesService schedulesService)
    {
        _schedulesService = schedulesService;
    }

    private bool CanSeeDrafts =>
        User.IsInRole(nameof(UserRole.Moderator)) || User.IsInRole(nameof(UserRole.Admin));

    [HttpGet]
    public async Task<ActionResult<PagedResult<ScheduleResponse>>> GetListAsync(
        [FromQuery] Guid? regionId = null,
        [FromQuery] ScheduleStatus? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _schedulesService.GetListAsync(
            regionId,
            status,
            CanSeeDrafts,
            page,
            pageSize,
            cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ScheduleDetailsResponse>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var response = await _schedulesService.GetAsync(id, CanSeeDrafts, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    [HttpPost]
    [Authorize(Roles = ModeratorRoles)]
    public async Task<ActionResult<ScheduleResponse>> CreateAsync(
        CreateScheduleRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _schedulesService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetAsync), new { id = response.Id }, response);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = ModeratorRoles)]
    public async Task<ActionResult<ScheduleResponse>> RenameAsync(
        Guid id,
        UpdateScheduleRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _schedulesService.RenameAsync(id, request, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = ModeratorRoles)]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await _schedulesService.DeleteAsync(id, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost("{id:guid}/publish")]
    [Authorize(Roles = ModeratorRoles)]
    public async Task<ActionResult<ScheduleDetailsResponse>> PublishAsync(Guid id, CancellationToken cancellationToken)
    {
        var response = await _schedulesService.PublishAsync(id, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    [HttpPost("{id:guid}/slots")]
    [Authorize(Roles = ModeratorRoles)]
    public async Task<ActionResult<ScheduleSlotResponse>> AddSlotAsync(
        Guid id,
        AddScheduleSlotRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _schedulesService.AddSlotAsync(id, request, cancellationToken);
        return response is null ? NotFound() : StatusCode(StatusCodes.Status201Created, response);
    }

    [HttpDelete("{id:guid}/slots/{slotId:guid}")]
    [Authorize(Roles = ModeratorRoles)]
    public async Task<IActionResult> RemoveSlotAsync(Guid id, Guid slotId, CancellationToken cancellationToken)
    {
        var result = await _schedulesService.RemoveSlotAsync(id, slotId, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost("{id:guid}/constraints")]
    [Authorize(Roles = ModeratorRoles)]
    public async Task<ActionResult<ScheduleConstraintResponse>> AddConstraintAsync(
        Guid id,
        AddScheduleConstraintRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _schedulesService.AddConstraintAsync(id, request, cancellationToken);
        return response is null ? NotFound() : StatusCode(StatusCodes.Status201Created, response);
    }

    [HttpDelete("{id:guid}/constraints/{constraintId:guid}")]
    [Authorize(Roles = ModeratorRoles)]
    public async Task<IActionResult> RemoveConstraintAsync(
        Guid id,
        Guid constraintId,
        CancellationToken cancellationToken)
    {
        var result = await _schedulesService.RemoveConstraintAsync(id, constraintId, cancellationToken);
        return result.ToActionResult(this);
    }
}
