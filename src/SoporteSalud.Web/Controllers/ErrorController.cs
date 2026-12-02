using Microsoft.AspNetCore.Mvc;

namespace SoporteSalud.Web.Controllers;

/// <summary>Páginas de error: /error/404 para rutas que no existen y /error para fallos inesperados.</summary>
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class ErrorController : Controller
{
    [Route("error/{code:int?}")]
    public IActionResult Index(int? code) => code == StatusCodes.Status404NotFound
        ? new ViewResult { ViewName = "NotFound", StatusCode = StatusCodes.Status404NotFound }
        : new ViewResult { ViewName = "Error", StatusCode = code ?? StatusCodes.Status500InternalServerError };
}
