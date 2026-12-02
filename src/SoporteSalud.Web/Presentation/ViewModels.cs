using SoporteSalud.Web.Data;
using SoporteSalud.Web.Domain;
using SoporteSalud.Web.Metrics;

namespace SoporteSalud.Web.Presentation;

/// <param name="NextMonth">null si el mes elegido es el actual (no se navega al futuro).</param>
public sealed record DashboardViewModel(DashboardMetrics Metrics, YearMonth PreviousMonth, YearMonth? NextMonth);

public sealed record TicketListViewModel(TicketPage Page, Status? Status, Priority? Priority, string? Query);
