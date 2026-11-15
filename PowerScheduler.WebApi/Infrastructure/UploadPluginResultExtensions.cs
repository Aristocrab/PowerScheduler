using Microsoft.AspNetCore.Mvc;
using PowerScheduler.Application.Features.Plugins.Dtos;

namespace PowerScheduler.WebApi.Infrastructure;

public static class UploadPluginResultExtensions
{
    public static IActionResult ToActionResult(this UploadPluginResult result, ControllerBase controller) => result switch
    {
        { Outcome: UploadPluginOutcome.Uploaded, Plugin: { } plugin } =>
            controller.CreatedAtAction("GetAsync", new { id = plugin.Id }, plugin),
        { Outcome: UploadPluginOutcome.InvalidFile } => controller.BadRequest(new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Invalid plugin file",
            Detail = result.Error
        }),
        { Outcome: UploadPluginOutcome.AlreadyExists } => controller.Conflict(new ProblemDetails
        {
            Status = StatusCodes.Status409Conflict,
            Title = "Conflict",
            Detail = result.Error
        }),
        _ => controller.StatusCode(StatusCodes.Status500InternalServerError)
    };
}
