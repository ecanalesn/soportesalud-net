using SoporteSalud.Web.Data;
using SoporteSalud.Web.Domain;

namespace SoporteSalud.Web.Metrics;

/// <summary>Une la base de datos, el reloj y el cálculo. La hora sale de <see cref="TimeProvider"/> para poder fijarla en las pruebas.</summary>
public sealed class MetricsService(ITicketRepository repository, TimeProvider clock, MetricsCalculator calculator)
{
    public YearMonth CurrentMonth() => YearMonth.From(calculator.LocalDate(Now()));

    public async Task<DashboardMetrics> ForMonthAsync(YearMonth month, CancellationToken ct = default)
    {
        var tickets = await repository.FindActiveBetweenAsync(calculator.Start(month), calculator.End(month), ct);
        return calculator.Calculate(tickets, month, Now());
    }

    private DateTime Now() => clock.GetUtcNow().UtcDateTime;
}
