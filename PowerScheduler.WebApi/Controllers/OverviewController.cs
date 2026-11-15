using Microsoft.AspNetCore.Mvc;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Overview.Dtos;
using PowerScheduler.Application.Features.Overview.Services;

namespace PowerScheduler.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class OverviewController : ControllerBase
{
    private readonly IOverviewService _overviewService;

    public OverviewController(IOverviewService overviewService)
    {
        _overviewService = overviewService;
    }

    [HttpGet]
    public async Task<ActionResult<OverviewResponse>> GetOverviewAsync(CancellationToken cancellationToken)
    {
        return Ok(await _overviewService.GetOverviewAsync(cancellationToken));
    }

    [HttpGet("map")]
    public async Task<ActionResult<PagedResult<RegionMapResponse>>> GetMapAsync(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _overviewService.GetMapAsync(page, pageSize, cancellationToken));
    }

    [HttpGet("map/{regionId:guid}")]
    public async Task<ActionResult<RegionMapResponse>> GetRegionMapAsync(
        Guid regionId,
        CancellationToken cancellationToken)
    {
        var response = await _overviewService.GetRegionMapAsync(regionId, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }
}
