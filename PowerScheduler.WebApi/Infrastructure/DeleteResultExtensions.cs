using Microsoft.AspNetCore.Mvc;
using PowerScheduler.Application.Common;

namespace PowerScheduler.WebApi.Infrastructure;

public static class DeleteResultExtensions
{
    public static IActionResult ToActionResult(this DeleteResult result, ControllerBase controller) => result switch
    {
        DeleteResult.Deleted => controller.NoContent(),
        DeleteResult.NotFound => controller.NotFound(),
        DeleteResult.HasDependents => controller.Conflict(new ProblemDetails
        {
            Status = StatusCodes.Status409Conflict,
            Title = "Conflict",
            Detail = "The resource has dependents and cannot be deleted."
        }),
        _ => controller.StatusCode(StatusCodes.Status500InternalServerError)
    };
}
