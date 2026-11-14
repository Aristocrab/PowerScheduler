using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NodaTime;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.PublicHolidays.Dtos;
using PowerScheduler.Application.Features.PublicHolidays.Services;
using PowerScheduler.Domain.Enums;
using PowerScheduler.WebApi.Infrastructure;

namespace PowerScheduler.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class PublicHolidaysController : ControllerBase
{
    private const string ModeratorRoles = nameof(UserRole.Moderator) + "," + nameof(UserRole.Admin);

    private readonly IPublicHolidaysService _publicHolidaysService;

    public PublicHolidaysController(IPublicHolidaysService publicHolidaysService)
    {
        _publicHolidaysService = publicHolidaysService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<PublicHolidayResponse>>> GetListAsync(
        [FromQuery] LocalDate? from = null,
        [FromQuery] LocalDate? to = null,
        [FromQuery] Guid? regionId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _publicHolidaysService.GetListAsync(from, to, regionId, page, pageSize, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PublicHolidayResponse>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var response = await _publicHolidaysService.GetAsync(id, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    [HttpPost]
    [Authorize(Roles = ModeratorRoles)]
    public async Task<ActionResult<PublicHolidayResponse>> CreateAsync(
        CreatePublicHolidayRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _publicHolidaysService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetAsync), new { id = response.Id }, response);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = ModeratorRoles)]
    public async Task<ActionResult<PublicHolidayResponse>> UpdateAsync(
        Guid id,
        UpdatePublicHolidayRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _publicHolidaysService.UpdateAsync(id, request, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = ModeratorRoles)]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await _publicHolidaysService.DeleteAsync(id, cancellationToken);
        return result.ToActionResult(this);
    }
}
