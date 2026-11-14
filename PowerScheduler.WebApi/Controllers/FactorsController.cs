using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Factors.Dtos;
using PowerScheduler.Application.Features.Factors.Services;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class FactorsController : ControllerBase
{
    private readonly IFactorsService _factorsService;

    public FactorsController(IFactorsService factorsService)
    {
        _factorsService = factorsService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<FactorResponse>>> GetListAsync(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _factorsService.GetListAsync(page, pageSize, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<FactorResponse>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var response = await _factorsService.GetAsync(id, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    [HttpPut("{id:guid}/weight")]
    [Authorize(Roles = nameof(UserRole.Moderator) + "," + nameof(UserRole.Admin))]
    public async Task<ActionResult<FactorResponse>> UpdateWeightAsync(
        Guid id,
        UpdateFactorWeightRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _factorsService.UpdateWeightAsync(id, request, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }
}
