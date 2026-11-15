using Microsoft.AspNetCore.Mvc;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Schedules.Dtos;
using PowerScheduler.Application.Features.Schedules.Services;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.WebApi.Controllers;

/// <summary>
/// Generated schedules, read-only: they are built and rebuilt by the generator, never by hand.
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
}
