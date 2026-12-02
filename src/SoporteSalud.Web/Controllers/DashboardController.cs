using Microsoft.AspNetCore.Mvc;
using SoporteSalud.Web.Domain;
using SoporteSalud.Web.Metrics;
using SoporteSalud.Web.Presentation;

namespace SoporteSalud.Web.Controllers;

public sealed class DashboardController(MetricsService metrics) : Controller
{
    /// <summary>Panel de indicadores del mes elegido (por defecto, el actual). Las gráficas piden los datos a /api/metrics.</summary>
    [HttpGet("/")]
    public async Task<IActionResult> Index(string? month, CancellationToken ct)
    {
        var current = metrics.CurrentMonth();
        var selected = YearMonth.TryParse(month, out var parsed) ? parsed : current;
        var data = await metrics.ForMonthAsync(selected, ct);
        return View(new DashboardViewModel(data, selected.AddMonths(-1), selected < current ? selected.AddMonths(1) : null));
    }

    /// <summary>Informe mensual para dirección, descargable como CSV.</summary>
    [HttpGet("/reports/monthly.csv")]
    public async Task<IActionResult> MonthlyReport(string? month, CancellationToken ct)
    {
        var selected = YearMonth.TryParse(month, out var parsed) ? parsed : metrics.CurrentMonth();
        var report = await metrics.ForMonthAsync(selected, ct);
        return File(MonthlyReportCsv.ToBytes(report), "text/csv; charset=utf-8", MonthlyReportCsv.FileName(report));
    }
}
