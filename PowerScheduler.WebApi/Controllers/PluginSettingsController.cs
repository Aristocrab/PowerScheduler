using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PowerScheduler.Application.Features.Plugins.Dtos;
using PowerScheduler.Application.Features.Plugins.Services;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.WebApi.Controllers;

/// <summary>
/// The settings that plugins declare. Staff can read them, only an administrator can change them.
/// Secret values are never returned.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class PluginSettingsController : ControllerBase
{
    private const string ModeratorRoles = nameof(UserRole.Moderator) + "," + nameof(UserRole.Admin);

    private readonly IPluginSettingsService _settings;

    public PluginSettingsController(IPluginSettingsService settings)
    {
        _settings = settings;
    }

    [HttpGet]
    [Authorize(Roles = ModeratorRoles)]
    public async Task<ActionResult<IReadOnlyList<PluginSettingsSectionResponse>>> GetAsync(CancellationToken cancellationToken)
    {
        return Ok(await _settings.GetSectionsAsync(cancellationToken));
    }

    [HttpPut("{pluginId:guid}")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<PluginSettingsSectionResponse>> UpdateAsync(
        Guid pluginId,
        UpdatePluginSettingsRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _settings.UpdateAsync(pluginId, request, cancellationToken));
    }
}
