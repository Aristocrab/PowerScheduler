using Microsoft.AspNetCore.Mvc;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Calculations.Dtos;
using PowerScheduler.Application.Features.Calculations.Services;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.WebApi.Controllers;

/// <summary>
/// The history of schedule generations, read-only: runs are started by the system only.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class CalculationsController : ControllerBase
{
    private readonly ICalculationsService _calculationsService;

    public CalculationsController(ICalculationsService calculationsService)
    {
        _calculationsService = calculationsService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<CalculationResponse>>> GetListAsync(
        [FromQuery] Guid? regionId = null,
        [FromQuery] CalculationStatus? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _calculationsService.GetListAsync(regionId, status, page, pageSize, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CalculationResponse>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var response = await _calculationsService.GetAsync(id, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }
}
