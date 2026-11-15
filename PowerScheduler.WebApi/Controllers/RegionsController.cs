using Microsoft.AspNetCore.Mvc;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Regions.Dtos;
using PowerScheduler.Application.Features.Regions.Services;

namespace PowerScheduler.WebApi.Controllers;

/// <summary>
/// Regions are a fixed set created by the system: they can be read here, never created, changed or deleted.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class RegionsController : ControllerBase
{
    private readonly IRegionsService _regionsService;

    public RegionsController(IRegionsService regionsService)
    {
        _regionsService = regionsService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<RegionResponse>>> GetListAsync(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _regionsService.GetListAsync(page, pageSize, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<RegionDetailsResponse>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var response = await _regionsService.GetAsync(id, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }
}
