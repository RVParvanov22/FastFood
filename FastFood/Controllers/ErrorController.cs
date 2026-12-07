using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace FastFood.Controllers;

[AllowAnonymous]
public class ErrorController(ILogger<ErrorController> logger) : Controller
{
    [Route("Error/404")]
    public IActionResult NotFoundPage()
    {
        Response.StatusCode = StatusCodes.Status404NotFound;
        return View("NotFound");
    }

    [Route("Error/500")]
    public IActionResult ServerError()
    {
        var exception = HttpContext.Features.Get<IExceptionHandlerPathFeature>()?.Error;
        if (exception is not null)
            logger.LogError(exception, "Unhandled exception while processing {Path}", HttpContext.Features.Get<IExceptionHandlerPathFeature>()?.Path);

        Response.StatusCode = StatusCodes.Status500InternalServerError;
        return View("ServerError");
    }
}
