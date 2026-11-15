using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Plugins.Dtos;
using PowerScheduler.Application.Features.Plugins.Services;
using PowerScheduler.Domain.Enums;
using PowerScheduler.WebApi.Infrastructure;

namespace PowerScheduler.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class PluginsController : ControllerBase
{
    private const long MaxRequestBytes = 64L * 1024 * 1024;
    private const string ModeratorRoles = nameof(UserRole.Moderator) + "," + nameof(UserRole.Admin);

    private readonly IPluginsService _pluginsService;
    private readonly IPluginUploadService _pluginUploadService;

    public PluginsController(IPluginsService pluginsService, IPluginUploadService pluginUploadService)
    {
        _pluginsService = pluginsService;
        _pluginUploadService = pluginUploadService;
    }

    [HttpGet]
    [Authorize(Roles = ModeratorRoles)]
    public async Task<ActionResult<PagedResult<PluginResponse>>> GetListAsync(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _pluginsService.GetListAsync(page, pageSize, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = ModeratorRoles)]
    public async Task<ActionResult<PluginResponse>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var response = await _pluginsService.GetAsync(id, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    [HttpGet("{id:guid}/download")]
    [Authorize(Roles = ModeratorRoles)]
    public async Task<IActionResult> DownloadAsync(Guid id, CancellationToken cancellationToken)
    {
        var download = await _pluginsService.GetDownloadAsync(id, cancellationToken);
        return download is null
            ? NotFound()
            : File(download.Content, "application/octet-stream", download.FileName);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await _pluginsService.DeleteAsync(id, cancellationToken);
        return result switch
        {
            PluginDeleteOutcome.Deleted => NoContent(),
            PluginDeleteOutcome.NotFound => NotFound(),
            PluginDeleteOutcome.BuiltIn => Problem(statusCode: StatusCodes.Status409Conflict, detail: "Built-in plugins cannot be deleted."),
            PluginDeleteOutcome.ActiveAlgorithm => Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: "Select another active algorithm before deleting this plugin."),
            PluginDeleteOutcome.FileInUse => Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: "The plugin DLL could not be removed. It may be in use or inaccessible."),
            _ => Problem(statusCode: StatusCodes.Status500InternalServerError)
        };
    }

    /// <summary>
    /// Stores a plugin DLL in the plugins folder. Plugins are registered at startup, so it becomes active
    /// after the next restart.
    /// </summary>
    [HttpPost("upload")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<IActionResult> UploadAsync(IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        var result = await _pluginUploadService.UploadAsync(
            new UploadPluginRequest { FileName = file.FileName, Content = content },
            cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost("{id:guid}/enable")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<PluginResponse>> EnableAsync(Guid id, CancellationToken cancellationToken)
    {
        var response = await _pluginsService.SetEnabledAsync(id, true, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    [HttpPost("{id:guid}/disable")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<PluginResponse>> DisableAsync(Guid id, CancellationToken cancellationToken)
    {
        var response = await _pluginsService.SetEnabledAsync(id, false, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }
}
