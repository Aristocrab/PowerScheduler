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
    private readonly ISettingsService _settingsService;

    public SettingsController(ISettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    [HttpGet]
    [Authorize(Roles = nameof(UserRole.Moderator) + "," + nameof(UserRole.Admin))]
    public async Task<ActionResult<SettingsResponse>> GetAsync(CancellationToken cancellationToken)
    {
        return Ok(await _settingsService.GetAsync(cancellationToken));
    }

    [HttpPut]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<SettingsResponse>> UpdateAsync(
        UpdateSettingsRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _settingsService.UpdateAsync(request, cancellationToken));
    }

    /// <summary>
    /// Resets only the generation settings (horizon, slot length, automatic generation, critical cuts).
    /// </summary>
    [HttpPost("reset-generation")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<SettingsResponse>> ResetGenerationAsync(CancellationToken cancellationToken)
    {
        return Ok(await _settingsService.ResetGenerationDefaultsAsync(cancellationToken));
    }
}
