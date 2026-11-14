using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Regions.Dtos;
using PowerScheduler.Application.Features.Regions.Services;
using PowerScheduler.Domain.Enums;
using PowerScheduler.WebApi.Infrastructure;

namespace PowerScheduler.WebApi.Controllers;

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

    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<RegionResponse>> CreateAsync(
        CreateRegionRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _regionsService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetAsync), new { id = response.Id }, response);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<RegionResponse>> UpdateAsync(
        Guid id,
        UpdateRegionRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _regionsService.UpdateAsync(id, request, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await _regionsService.DeleteAsync(id, cancellationToken);
        return result.ToActionResult(this);
    }
}
