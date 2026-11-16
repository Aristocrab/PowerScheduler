using Microsoft.AspNetCore.Mvc;
using PowerScheduler.Application.Features.Plugins.Dtos;
using PowerScheduler.Application.Features.Plugins.Services;

namespace PowerScheduler.WebApi.Controllers;

/// <summary>
/// The dashboard widgets that plugins provide. Like the dashboard itself, they are open to everyone.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class WidgetsController : ControllerBase
{
    private readonly IPluginWidgetsService _widgets;

    public WidgetsController(IPluginWidgetsService widgets)
    {
        _widgets = widgets;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<WidgetDescriptorResponse>>> GetListAsync(CancellationToken cancellationToken)
    {
        return Ok(await _widgets.GetListAsync(cancellationToken));
    }

    /// <param name="key">The widget key.</param>
    /// <param name="language">"uk" or "en": the language the widget should write its texts in.</param>
    [HttpGet("{key}/data")]
    public async Task<ActionResult<WidgetDataResponse>> GetDataAsync(
        string key,
        [FromQuery] string language = "uk",
        CancellationToken cancellationToken = default)
    {
        var data = await _widgets.GetDataAsync(key, language, cancellationToken);
        return data is null ? NotFound() : Ok(data);
    }
}
