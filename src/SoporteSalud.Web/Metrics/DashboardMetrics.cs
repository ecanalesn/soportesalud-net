using SoporteSalud.Web.Domain;

namespace SoporteSalud.Web.Metrics;

/// <summary>
/// Indicadores de un mes. Los tiempos van en horas con un decimal y los porcentajes de 0 a 100;
/// son null cuando no hay datos (por ejemplo, ningún ticket resuelto en el mes).
/// Es también la respuesta de GET /api/metrics.
/// </summary>
public sealed record DashboardMetrics(
    YearMonth Month,
    Summary Summary,
    IReadOnlyList<PriorityMetrics> ByPriority,
    IReadOnlyList<CategoryCount> ByCategory,
    IReadOnlyList<DailyCount> Daily,
    IReadOnlyList<AgingTicket> OldestOpen);

/// <param name="Backlog">Pendientes al cierre del periodo (o ahora, si es el mes en curso).</param>
/// <param name="OverdueBacklog">Pendientes que ya han superado su objetivo de resolución.</param>
public sealed record Summary(
    int Created,
    int Resolved,
    int Backlog,
    int Open,
    int InProgress,
    int OverdueBacklog,
    double? AvgResponseHours,
    double? MedianResponseHours,
    double? AvgResolutionHours,
    double? MedianResolutionHours,
    double? ResponseSlaPct,
    double? ResolutionSlaPct);

public sealed record PriorityMetrics(
    Priority Priority,
    string Label,
    int Created,
    int Resolved,
    double? AvgResponseHours,
    double? AvgResolutionHours,
    double? ResponseSlaPct,
    double? ResolutionSlaPct,
    double ResponseTargetHours,
    double ResolutionTargetHours);

public sealed record CategoryCount(Category Category, string Label, int Created);

public sealed record DailyCount(DateOnly Date, int Created, int Resolved);

public sealed record AgingTicket(long Id, string Title, Priority Priority, Status Status, DateTime CreatedAt,
                                 double AgeHours, bool Overdue);
