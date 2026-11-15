using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Algorithms.Dtos;
using PowerScheduler.Application.Features.Algorithms.Services;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AlgorithmsController : ControllerBase
{
    private readonly IAlgorithmsService _algorithmsService;

    public AlgorithmsController(IAlgorithmsService algorithmsService)
    {
        _algorithmsService = algorithmsService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<AlgorithmResponse>>> GetListAsync(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _algorithmsService.GetListAsync(page, pageSize, cancellationToken));
    }

    [HttpPut("active")]
    [Authorize(Roles = nameof(UserRole.Moderator) + "," + nameof(UserRole.Admin))]
    public async Task<ActionResult<AlgorithmResponse>> SelectActiveAsync(
        SelectActiveAlgorithmRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _algorithmsService.SelectActiveAsync(request, cancellationToken));
    }
}
