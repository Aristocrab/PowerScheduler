using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Schedules.Dtos;
using PowerScheduler.Application.Features.Schedules.Services;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.WebApi.Controllers;

/// <summary>
/// Generated schedules: read-only. They are built and rebuilt by the generator, never edited by hand; the only
/// write is asking the generator to run now.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class SchedulesController : ControllerBase
{
    private readonly ISchedulesService _schedulesService;

    public SchedulesController(ISchedulesService schedulesService)
    {
        _schedulesService = schedulesService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<ScheduleResponse>>> GetListAsync(
        [FromQuery] Guid? regionId = null,
        [FromQuery] ScheduleStatus? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _schedulesService.GetListAsync(regionId, status, page, pageSize, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ScheduleDetailsResponse>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var response = await _schedulesService.GetAsync(id, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    /// <summary>
    /// Runs the same generation the system starts every day: every region that has a capacity is queued.
    /// </summary>
    [HttpPost("generate")]
    [Authorize(Roles = nameof(UserRole.Moderator) + "," + nameof(UserRole.Admin))]
    public async Task<ActionResult<GenerateSchedulesResponse>> GenerateAsync(CancellationToken cancellationToken)
    {
        var queued = await _schedulesService.GenerateAsync(cancellationToken);
        return Accepted(new GenerateSchedulesResponse { QueuedRuns = queued });
    }
}
