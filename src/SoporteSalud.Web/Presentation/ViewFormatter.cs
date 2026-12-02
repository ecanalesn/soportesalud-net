using System.Globalization;
using SoporteSalud.Web.Domain;

namespace SoporteSalud.Web.Presentation;

/// <summary>
/// Formato de fechas, duraciones y cifras para las vistas: <c>@Fmt.DateTime(t.CreatedAt)</c>.
/// Las fechas se guardan en UTC y aquí se muestran en la zona horaria configurada.
/// </summary>
public sealed class ViewFormatter(TimeProvider clock, TimeZoneInfo zone)
{
    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-ES");
    private const string Empty = "—";

    public DateTime Now => clock.GetUtcNow().UtcDateTime;

    public string DateTime(DateTime? utc) =>
        utc is { } value ? TimeZoneInfo.ConvertTimeFromUtc(value, zone).ToString("dd/MM/yyyy HH:mm", Spanish) : Empty;

    /// <summary>"45 min", "3 h 20 min", "2 d 5 h".</summary>
    public string Duration(TimeSpan? duration)
    {
        if (duration is not { } value)
        {
            return Empty;
        }
        long minutes = (long)value.TotalMinutes;
        if (minutes < 60)
        {
            return $"{minutes} min";
        }
        if (minutes < 24 * 60)
        {
            return $"{minutes / 60} h" + (minutes % 60 == 0 ? "" : $" {minutes % 60} min");
        }
        long hours = minutes / 60;
        return $"{hours / 24} d" + (hours % 24 == 0 ? "" : $" {hours % 24} h");
    }

    /// <summary>2013,7 horas → "83 d 21 h".</summary>
    public string DurationFromHours(double hours) => Duration(TimeSpan.FromMinutes(Math.Round(hours * 60)));

    /// <summary>Horas con un decimal y coma decimal: "4,5 h".</summary>
    public string Hours(double? hours) => hours is { } value ? value.ToString("F1", Spanish) + " h" : Empty;

    public string Percent(double? percent) => percent is { } value ? value.ToString("F1", Spanish) + " %" : Empty;

    /// <summary>"Octubre 2026".</summary>
    public string Month(YearMonth month)
    {
        var name = Spanish.DateTimeFormat.GetMonthName(month.Month);
        return char.ToUpper(name[0], Spanish) + name[1..] + " " + month.Year;
    }

    /// <summary>Antigüedad de un ticket pendiente, o duración total si está resuelto.</summary>
    public string Age(Ticket ticket) => Duration((ticket.ResolvedAt ?? Now) - ticket.CreatedAt);

    public bool ResponseSlaMet(Ticket ticket) => ticket.ResponseSlaMet(Now);

    public bool ResolutionSlaMet(Ticket ticket) => ticket.ResolutionSlaMet(Now);
}
