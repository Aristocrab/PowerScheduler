using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PowerScheduler.Application.Features.Settings.Dtos;
using PowerScheduler.Application.Features.Settings.Services;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class SettingsController : ControllerBase
{
    private const string ModeratorRoles = nameof(UserRole.Moderator) + "," + nameof(UserRole.Admin);

    private readonly ISettingsService _settingsService;

    public SettingsController(ISettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    [HttpGet]
    [Authorize(Roles = ModeratorRoles)]
    public async Task<ActionResult<SettingsResponse>> GetAsync(CancellationToken cancellationToken)
    {
        return Ok(await _settingsService.GetAsync(cancellationToken));
    }

    [HttpPut("generation")]
    [Authorize(Roles = ModeratorRoles)]
    public async Task<ActionResult<SettingsResponse>> UpdateGenerationAsync(
        UpdateGenerationSettingsRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _settingsService.UpdateGenerationAsync(request, cancellationToken));
    }

    [HttpPut("ai")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<SettingsResponse>> UpdateAiAsync(
        UpdateAiSettingsRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _settingsService.UpdateAiAsync(request, cancellationToken));
    }

    [HttpPost("ai/models")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<AiModelsResponse>> ListAiModelsAsync(
        ListAiModelsRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _settingsService.ListAiModelsAsync(request, cancellationToken));
    }

    /// <summary>
    /// Resets only the generation settings (horizon, slot length, automatic generation, critical cuts).
    /// </summary>
    [HttpPost("reset-generation")]
    [Authorize(Roles = ModeratorRoles)]
    public async Task<ActionResult<SettingsResponse>> ResetGenerationAsync(CancellationToken cancellationToken)
    {
        return Ok(await _settingsService.ResetGenerationDefaultsAsync(cancellationToken));
    }
}
