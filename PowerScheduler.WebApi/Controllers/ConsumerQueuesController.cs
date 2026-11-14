using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.ConsumerQueues.Dtos;
using PowerScheduler.Application.Features.ConsumerQueues.Services;
using PowerScheduler.Domain.Enums;
using PowerScheduler.WebApi.Infrastructure;

namespace PowerScheduler.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ConsumerQueuesController : ControllerBase
{
    private readonly IConsumerQueuesService _consumerQueuesService;

    public ConsumerQueuesController(IConsumerQueuesService consumerQueuesService)
    {
        _consumerQueuesService = consumerQueuesService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<ConsumerQueueResponse>>> GetListAsync(
        [FromQuery] Guid? regionId = null,
        [FromQuery] Guid? gridSectorId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _consumerQueuesService.GetListAsync(
            regionId,
            gridSectorId,
            page,
            pageSize,
            cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ConsumerQueueResponse>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var response = await _consumerQueuesService.GetAsync(id, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<ConsumerQueueResponse>> CreateAsync(
        CreateConsumerQueueRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _consumerQueuesService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetAsync), new { id = response.Id }, response);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<ConsumerQueueResponse>> UpdateAsync(
        Guid id,
        UpdateConsumerQueueRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _consumerQueuesService.UpdateAsync(id, request, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await _consumerQueuesService.DeleteAsync(id, cancellationToken);
        return result.ToActionResult(this);
    }
}
