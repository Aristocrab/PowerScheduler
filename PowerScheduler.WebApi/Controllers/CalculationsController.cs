using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Calculations.Dtos;
using PowerScheduler.Application.Features.Calculations.Services;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class CalculationsController : ControllerBase
{
    private const string ModeratorRoles = nameof(UserRole.Moderator) + "," + nameof(UserRole.Admin);

    private readonly ICalculationsService _calculationsService;

    public CalculationsController(ICalculationsService calculationsService)
    {
        _calculationsService = calculationsService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<CalculationResponse>>> GetListAsync(
        [FromQuery] Guid? scheduleId = null,
        [FromQuery] CalculationStatus? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _calculationsService.GetListAsync(scheduleId, status, page, pageSize, cancellationToken));
    }

    [HttpGet("solvers")]
    public async Task<ActionResult<PagedResult<SolverResponse>>> GetSolversAsync(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _calculationsService.GetSolversAsync(page, pageSize, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CalculationResponse>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var response = await _calculationsService.GetAsync(id, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    [HttpPost]
    [Authorize(Roles = ModeratorRoles)]
    public async Task<ActionResult<CalculationResponse>> CreateAsync(
        CreateCalculationRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _calculationsService.CreateAsync(request, cancellationToken);
        return AcceptedAtAction(nameof(GetAsync), new { id = response.Id }, response);
    }
}
