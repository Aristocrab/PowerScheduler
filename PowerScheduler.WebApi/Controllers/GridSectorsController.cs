using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.GridSectors.Dtos;
using PowerScheduler.Application.Features.GridSectors.Services;
using PowerScheduler.Domain.Enums;
using PowerScheduler.WebApi.Infrastructure;

namespace PowerScheduler.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class GridSectorsController : ControllerBase
{
    private readonly IGridSectorsService _gridSectorsService;

    public GridSectorsController(IGridSectorsService gridSectorsService)
    {
        _gridSectorsService = gridSectorsService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<GridSectorResponse>>> GetListAsync(
        [FromQuery] Guid? regionId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _gridSectorsService.GetListAsync(regionId, page, pageSize, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GridSectorResponse>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var response = await _gridSectorsService.GetAsync(id, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<GridSectorResponse>> CreateAsync(
        CreateGridSectorRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _gridSectorsService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetAsync), new { id = response.Id }, response);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<GridSectorResponse>> UpdateAsync(
        Guid id,
        UpdateGridSectorRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _gridSectorsService.UpdateAsync(id, request, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await _gridSectorsService.DeleteAsync(id, cancellationToken);
        return result.ToActionResult(this);
    }
}
