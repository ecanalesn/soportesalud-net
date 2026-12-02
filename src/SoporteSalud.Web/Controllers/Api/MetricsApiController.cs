using Microsoft.AspNetCore.Mvc;
using SoporteSalud.Web.Domain;
using SoporteSalud.Web.Metrics;

namespace SoporteSalud.Web.Controllers.Api;

/// <summary>Indicadores de un mes en JSON: los consume el panel (Chart.js) y cualquier otra herramienta.</summary>
[ApiController]
[Route("api/metrics")]
public sealed class MetricsApiController(MetricsService metrics) : ControllerBase
{
    /// <summary><c>GET /api/metrics?month=2026-10</c>; sin parámetro, el mes en curso.</summary>
    [HttpGet]
    public async Task<ActionResult<DashboardMetrics>> Get(string? month, CancellationToken ct)
    {
        YearMonth selected;
        if (string.IsNullOrEmpty(month))
        {
            selected = metrics.CurrentMonth();
        }
        else if (!YearMonth.TryParse(month, out selected))
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Petición no válida",
                           detail: "Mes no válido: se espera AAAA-MM, por ejemplo 2026-10");
        }
        return await metrics.ForMonthAsync(selected, ct);
    }
}
