using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Capacity.Dtos;
using PowerScheduler.Application.Features.Capacity.Services;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = nameof(UserRole.Moderator) + "," + nameof(UserRole.Admin))]
public sealed class CapacityController : ControllerBase
{
    private readonly ICapacityService _capacityService;

    public CapacityController(ICapacityService capacityService)
    {
        _capacityService = capacityService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<RegionCapacityResponse>>> GetListAsync(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _capacityService.GetListAsync(page, pageSize, cancellationToken));
    }

    [HttpPut("{regionId:guid}")]
    public async Task<ActionResult<RegionCapacityResponse>> UpdateAsync(
        Guid regionId,
        UpdateRegionCapacityRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _capacityService.UpdateAsync(regionId, request, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }
}
