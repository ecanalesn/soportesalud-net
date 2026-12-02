using SoporteSalud.Web.Domain;

namespace SoporteSalud.Web.Metrics;

/// <summary>
/// Calcula los indicadores de un mes a partir de una lista de tickets. No accede a la base de datos
/// ni al reloj del sistema: todo entra por parámetro, así que se prueba con datos fijos.
/// <list type="bullet">
///   <item><b>Tiempo de respuesta</b>: de la creación a la primera respuesta, para los tickets respondidos en el mes.</item>
///   <item><b>Tiempo de resolución</b>: de la creación a la resolución, para los tickets resueltos en el mes.</item>
///   <item><b>Cumplimiento de SLA</b>: porcentaje de esos tickets que estuvo dentro del objetivo de su prioridad.</item>
/// </list>
/// Los tiempos son horas naturales (24×7), no horario laboral. Los días se agrupan en la zona horaria indicada.
/// </summary>
public sealed class MetricsCalculator(TimeZoneInfo zone)
{
    private const int OldestOpenLimit = 5;

    public TimeZoneInfo Zone => zone;

    /// <summary>Primer instante del mes, en UTC.</summary>
    public DateTime Start(YearMonth month) =>
        TimeZoneInfo.ConvertTimeToUtc(month.FirstDay.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified), zone);

    /// <summary>Primer instante del mes siguiente, en UTC (el periodo es [Start, End)).</summary>
    public DateTime End(YearMonth month) => Start(month.AddMonths(1));

    /// <summary>Fecha local (en la zona configurada) de un instante UTC.</summary>
    public DateOnly LocalDate(DateTime utc) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utc, zone));

    public DashboardMetrics Calculate(IReadOnlyCollection<Ticket> tickets, YearMonth month, DateTime now)
    {
        var from = Start(month);
        var to = End(month);
        // Para el mes en curso, la "foto" de pendientes se toma ahora, no a final de mes
        var cut = now < to ? now : to;

        var created = tickets.Where(t => Within(t.CreatedAt, from, to)).ToList();
        var responded = tickets.Where(t => Within(t.FirstResponseAt, from, to)).ToList();
        var resolved = tickets.Where(t => Within(t.ResolvedAt, from, to)).ToList();
        var backlog = tickets.Where(t => t.CreatedAt < cut && (t.ResolvedAt is null || t.ResolvedAt >= cut)).ToList();

        bool StartedBeforeCut(Ticket t) => t.FirstResponseAt < cut;
        int inProgress = backlog.Count(StartedBeforeCut);
        int overdue = backlog.Count(t => !t.ResolutionSlaMet(cut));

        var summary = new Summary(
            created.Count,
            resolved.Count,
            backlog.Count,
            backlog.Count - inProgress,
            inProgress,
            overdue,
            AverageHours(responded.Select(t => t.ResponseTime)),
            MedianHours(responded.Select(t => t.ResponseTime)),
            AverageHours(resolved.Select(t => t.ResolutionTime)),
            MedianHours(resolved.Select(t => t.ResolutionTime)),
            Percentage(responded, t => t.ResponseSlaMet(cut)),
            Percentage(resolved, t => t.ResolutionSlaMet(cut)));

        var byPriority = Enum.GetValues<Priority>().Select(priority =>
        {
            var respondedP = responded.Where(t => t.Priority == priority).ToList();
            var resolvedP = resolved.Where(t => t.Priority == priority).ToList();
            return new PriorityMetrics(
                priority,
                priority.Label(),
                created.Count(t => t.Priority == priority),
                resolvedP.Count,
                AverageHours(respondedP.Select(t => t.ResponseTime)),
                AverageHours(resolvedP.Select(t => t.ResolutionTime)),
                Percentage(respondedP, t => t.ResponseSlaMet(cut)),
                Percentage(resolvedP, t => t.ResolutionSlaMet(cut)),
                Hours(priority.ResponseTarget()),
                Hours(priority.ResolutionTarget()));
        }).ToList();

        var byCategory = Enum.GetValues<Category>()
            .Select(category => new CategoryCount(category, category.ShortLabel(), created.Count(t => t.Category == category)))
            .ToList();

        var daily = new List<DailyCount>();
        var lastDay = cut == to ? month.LastDay : LocalDate(cut);
        for (var day = month.FirstDay; day <= lastDay; day = day.AddDays(1))
        {
            var d = day;
            daily.Add(new DailyCount(d,
                created.Count(t => LocalDate(t.CreatedAt) == d),
                resolved.Count(t => LocalDate(t.ResolvedAt!.Value) == d)));
        }

        var oldestOpen = backlog
            .OrderBy(t => t.CreatedAt)
            .Take(OldestOpenLimit)
            .Select(t => new AgingTicket(t.Id, t.Title, t.Priority,
                StartedBeforeCut(t) ? Status.EN_CURSO : Status.ABIERTO,
                t.CreatedAt, Hours(cut - t.CreatedAt), !t.ResolutionSlaMet(cut)))
            .ToList();

        return new DashboardMetrics(month, summary, byPriority, byCategory, daily, oldestOpen);
    }

    // ------------------------------------------------------------------ utilidades

    private static bool Within(DateTime? instant, DateTime from, DateTime to) =>
        instant is { } value && value >= from && value < to;

    /// <summary>Segundos enteros de cada duración (las que no hay, se descartan).</summary>
    private static List<long> Seconds(IEnumerable<TimeSpan?> durations) =>
        durations.Where(d => d.HasValue).Select(d => (long)d!.Value.TotalSeconds).ToList();

    private static double? AverageHours(IEnumerable<TimeSpan?> durations)
    {
        var seconds = Seconds(durations);
        return seconds.Count == 0 ? null : Round1(seconds.Average() / 3600.0);
    }

    private static double? MedianHours(IEnumerable<TimeSpan?> durations)
    {
        var sorted = Seconds(durations).Order().ToList();
        if (sorted.Count == 0)
        {
            return null;
        }
        int middle = sorted.Count / 2;
        double seconds = sorted.Count % 2 == 1
            ? sorted[middle]
            : (sorted[middle - 1] + sorted[middle]) / 2.0;
        return Round1(seconds / 3600.0);
    }

    private static double? Percentage(IReadOnlyCollection<Ticket> tickets, Func<Ticket, bool> condition) =>
        tickets.Count == 0 ? null : Round1(100.0 * tickets.Count(condition) / tickets.Count);

    private static double Hours(TimeSpan duration) => Round1((long)duration.TotalSeconds / 3600.0);

    /// <summary>Un decimal, redondeando 0,05 hacia arriba (como Excel), no al par más cercano.</summary>
    private static double Round1(double value) => Math.Round(value, 1, MidpointRounding.AwayFromZero);
}
