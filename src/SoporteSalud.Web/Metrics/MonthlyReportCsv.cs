using System.Globalization;
using System.Text;

namespace SoporteSalud.Web.Metrics;

/// <summary>
/// Informe mensual para dirección en CSV, pensado para abrirse con doble clic en Excel en español:
/// separador punto y coma, coma decimal y BOM de UTF-8 (sin él, Excel estropea las tildes).
/// </summary>
public static class MonthlyReportCsv
{
    private const char Separator = ';';
    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-ES");

    public static string FileName(DashboardMetrics metrics) => $"informe-soportesalud-{metrics.Month}.csv";

    /// <summary>El fichero completo, con el BOM de UTF-8 delante.</summary>
    public static byte[] ToBytes(DashboardMetrics metrics) =>
        [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(Render(metrics))];

    public static string Render(DashboardMetrics metrics)
    {
        var s = metrics.Summary;
        var csv = new StringBuilder();
        Row(csv, "Informe mensual de soporte", metrics.Month.ToString());
        csv.Append('\n');
        Row(csv, "Indicador", "Valor");
        Row(csv, "Tickets creados", s.Created);
        Row(csv, "Tickets resueltos", s.Resolved);
        Row(csv, "Pendientes al cierre", s.Backlog);
        Row(csv, "Pendientes fuera de SLA", s.OverdueBacklog);
        Row(csv, "Tiempo medio de primera respuesta (h)", s.AvgResponseHours);
        Row(csv, "Mediana de primera respuesta (h)", s.MedianResponseHours);
        Row(csv, "Tiempo medio de resolución (h)", s.AvgResolutionHours);
        Row(csv, "Mediana de resolución (h)", s.MedianResolutionHours);
        Row(csv, "Cumplimiento SLA de respuesta (%)", s.ResponseSlaPct);
        Row(csv, "Cumplimiento SLA de resolución (%)", s.ResolutionSlaPct);
        csv.Append('\n');
        Row(csv, "Prioridad", "Creados", "Resueltos", "Respuesta media (h)", "Objetivo respuesta (h)",
            "Resolución media (h)", "Objetivo resolución (h)", "SLA respuesta (%)", "SLA resolución (%)");
        foreach (var p in metrics.ByPriority)
        {
            Row(csv, p.Label, p.Created, p.Resolved, p.AvgResponseHours, p.ResponseTargetHours,
                p.AvgResolutionHours, p.ResolutionTargetHours, p.ResponseSlaPct, p.ResolutionSlaPct);
        }
        return csv.ToString();
    }

    private static void Row(StringBuilder csv, params object?[] values)
    {
        csv.AppendJoin(Separator, values.Select(Format));
        csv.Append('\n');
    }

    private static string Format(object? value)
    {
        switch (value)
        {
            case null:
                return "";
            case double number:
                return number.ToString("F1", Spanish);
            case int whole:
                return whole.ToString(CultureInfo.InvariantCulture);
        }
        var text = value.ToString() ?? "";
        bool needsQuotes = text.Contains(Separator) || text.Contains('"') || text.Contains('\n');
        return needsQuotes ? '"' + text.Replace("\"", "\"\"") + '"' : text;
    }
}
