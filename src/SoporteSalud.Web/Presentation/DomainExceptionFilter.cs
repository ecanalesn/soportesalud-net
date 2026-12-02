using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using SoporteSalud.Web.Domain;

namespace SoporteSalud.Web.Presentation;

/// <summary>
/// Convierte los errores de negocio en respuestas HTTP.
/// En la API: formato estándar RFC 9457 (application/problem+json) con 404, 409 o 400.
/// En la web: un ticket que no existe muestra la página 404; el resto lo gestiona cada acción.
/// </summary>
public sealed class DomainExceptionFilter(ProblemDetailsFactory problems) : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        var (status, title) = context.Exception switch
        {
            TicketNotFoundException => (StatusCodes.Status404NotFound, "Ticket no encontrado"),
            TicketConflictException => (StatusCodes.Status409Conflict, "Cambio de estado no permitido"),
            InvalidTicketDataException => (StatusCodes.Status400BadRequest, "Petición no válida"),
            _ => (0, "")
        };
        if (status == 0)
        {
            return;
        }

        bool isApi = context.ActionDescriptor.EndpointMetadata.OfType<ApiControllerAttribute>().Any();
        if (isApi)
        {
            var problem = problems.CreateProblemDetails(context.HttpContext, status, title, detail: context.Exception.Message);
            context.Result = new ObjectResult(problem)
            {
                StatusCode = status,
                ContentTypes = { "application/problem+json" }
            };
        }
        else if (status == StatusCodes.Status404NotFound)
        {
            context.Result = new ViewResult { ViewName = "NotFound", StatusCode = status };
        }
        else
        {
            return;
        }
        context.ExceptionHandled = true;
    }
}
