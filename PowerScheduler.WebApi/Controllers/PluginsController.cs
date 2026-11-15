using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Plugins.Dtos;
using PowerScheduler.Application.Features.Plugins.Services;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = nameof(UserRole.Admin))]
public sealed class PluginsController : ControllerBase
{
    private readonly IPluginsService _pluginsService;

    public PluginsController(IPluginsService pluginsService)
    {
        _pluginsService = pluginsService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<PluginResponse>>> GetListAsync(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _pluginsService.GetListAsync(page, pageSize, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PluginResponse>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var response = await _pluginsService.GetAsync(id, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    [HttpPost("{id:guid}/enable")]
    public async Task<ActionResult<PluginResponse>> EnableAsync(Guid id, CancellationToken cancellationToken)
    {
        var response = await _pluginsService.SetEnabledAsync(id, true, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    [HttpPost("{id:guid}/disable")]
    public async Task<ActionResult<PluginResponse>> DisableAsync(Guid id, CancellationToken cancellationToken)
    {
        var response = await _pluginsService.SetEnabledAsync(id, false, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }
}
