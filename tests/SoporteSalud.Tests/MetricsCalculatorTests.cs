using SoporteSalud.Web.Domain;
using SoporteSalud.Web.Metrics;
using static SoporteSalud.Tests.TestData;

namespace SoporteSalud.Tests;

public class MetricsCalculatorTests
{
    private static readonly YearMonth October = new(2026, 10);
    // Ya ha terminado octubre: los pendientes se cuentan a fin de mes
    private static readonly DateTime AfterOctober = Utc(2026, 11, 15, 12);

    private readonly MetricsCalculator _calculator = new(Madrid);

    [Fact]
    public void El_mes_empieza_a_medianoche_hora_de_Madrid()
    {
        // 1 de octubre a las 00:00 en Madrid (verano, UTC+2) son las 22:00 UTC del 30 de septiembre
        Assert.Equal(Utc(2026, 9, 30, 22), _calculator.Start(October));
        // 1 de noviembre a las 00:00 en Madrid (invierno, UTC+1) son las 23:00 UTC del 31 de octubre
        Assert.Equal(Utc(2026, 10, 31, 23), _calculator.End(October));
    }

    [Fact]
    public void Cuenta_creados_y_resueltos_del_mes()
    {
        var tickets = new[]
        {
            NewTicket(Utc(2026, 10, 5, 9), responded: Utc(2026, 10, 5, 10), resolved: Utc(2026, 10, 6, 9)),
            NewTicket(Utc(2026, 10, 20, 9)),
            // Creado en septiembre y resuelto en octubre: cuenta como resuelto, no como creado
            NewTicket(Utc(2026, 9, 28, 9), responded: Utc(2026, 9, 28, 10), resolved: Utc(2026, 10, 2, 9))
        };

        var summary = _calculator.Calculate(tickets, October, AfterOctober).Summary;

        Assert.Equal(2, summary.Created);
        Assert.Equal(2, summary.Resolved);
        Assert.Equal(1, summary.Backlog);
        Assert.Equal(1, summary.Open);
        Assert.Equal(0, summary.InProgress);
    }

    [Fact]
    public void Media_y_mediana_de_respuesta_en_horas()
    {
        var start = Utc(2026, 10, 5, 9);
        var tickets = new[] { 1, 2, 9 }
            .Select(hours => NewTicket(start, responded: start.AddHours(hours)))
            .ToList();

        var summary = _calculator.Calculate(tickets, October, AfterOctober).Summary;

        Assert.Equal(4.0, summary.AvgResponseHours);
        // Con un ticket atascado, la mediana refleja mejor el caso típico
        Assert.Equal(2.0, summary.MedianResponseHours);
    }

    [Fact]
    public void Mediana_con_un_numero_par_de_tickets()
    {
        var start = Utc(2026, 10, 5, 9);
        var tickets = new[] { 1, 2, 4, 9 }
            .Select(hours => NewTicket(start, responded: start.AddHours(hours)))
            .ToList();

        Assert.Equal(3.0, _calculator.Calculate(tickets, October, AfterOctober).Summary.MedianResponseHours);
    }

    [Fact]
    public void Cumplimiento_de_SLA_por_prioridad()
    {
        var start = Utc(2026, 10, 5, 9);
        var tickets = new[]
        {
            // Crítica: objetivo de respuesta 1 h
            NewTicket(start, Priority.CRITICA, responded: start.AddMinutes(30)),
            NewTicket(start, Priority.CRITICA, responded: start.AddHours(2)),
            // Baja: objetivo de respuesta 24 h
            NewTicket(start, Priority.BAJA, responded: start.AddHours(23))
        };

        var metrics = _calculator.Calculate(tickets, October, AfterOctober);
        var critical = metrics.ByPriority.Single(p => p.Priority == Priority.CRITICA);
        var low = metrics.ByPriority.Single(p => p.Priority == Priority.BAJA);

        Assert.Equal(50.0, critical.ResponseSlaPct);
        Assert.Equal(1.0, critical.ResponseTargetHours);
        Assert.Equal(100.0, low.ResponseSlaPct);
        Assert.Equal(66.7, metrics.Summary.ResponseSlaPct);
    }

    [Fact]
    public void Sin_datos_los_indicadores_son_null()
    {
        var metrics = _calculator.Calculate([], October, AfterOctober);

        Assert.Null(metrics.Summary.AvgResponseHours);
        Assert.Null(metrics.Summary.MedianResolutionHours);
        Assert.Null(metrics.Summary.ResolutionSlaPct);
        Assert.All(metrics.ByPriority, p => Assert.Null(p.ResponseSlaPct));
    }

    [Fact]
    public void La_evolucion_diaria_cubre_el_mes_y_agrupa_en_hora_de_Madrid()
    {
        // 31 de octubre a las 23:30 UTC ya es 1 de noviembre en Madrid: no cuenta en octubre
        var tickets = new[]
        {
            NewTicket(Utc(2026, 10, 1, 7)),
            NewTicket(Utc(2026, 9, 30, 22, 30)),   // 1 de octubre a las 00:30 en Madrid
            NewTicket(Utc(2026, 10, 31, 23, 30))
        };

        var daily = _calculator.Calculate(tickets, October, AfterOctober).Daily;

        Assert.Equal(31, daily.Count);
        Assert.Equal(new DateOnly(2026, 10, 1), daily[0].Date);
        Assert.Equal(2, daily[0].Created);
        Assert.Equal(0, daily[^1].Created);
    }

    [Fact]
    public void En_el_mes_en_curso_la_evolucion_diaria_llega_hasta_hoy()
    {
        var now = Utc(2026, 10, 10, 12);

        var daily = _calculator.Calculate([], October, now).Daily;

        Assert.Equal(10, daily.Count);
    }

    [Fact]
    public void Los_pendientes_mas_antiguos_marcan_los_que_estan_fuera_de_SLA()
    {
        var now = Utc(2026, 10, 10, 12);
        var tickets = new[]
        {
            // Crítica sin resolver desde hace días: fuera de SLA
            NewTicket(Utc(2026, 10, 2, 9), Priority.CRITICA, responded: Utc(2026, 10, 2, 9, 30)),
            // Baja creada hace 2 horas: en plazo
            NewTicket(Utc(2026, 10, 10, 10), Priority.BAJA)
        };

        var metrics = _calculator.Calculate(tickets, October, now);

        Assert.Equal(1, metrics.Summary.OverdueBacklog);
        Assert.Equal(2, metrics.OldestOpen.Count);
        var oldest = metrics.OldestOpen[0];
        Assert.True(oldest.Overdue);
        Assert.Equal(Status.EN_CURSO, oldest.Status);
        Assert.Equal(195.0, oldest.AgeHours);
        Assert.False(metrics.OldestOpen[1].Overdue);
    }
}
