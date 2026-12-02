using SoporteSalud.Web.Domain;
using SoporteSalud.Web.Metrics;
using static SoporteSalud.Tests.TestData;

namespace SoporteSalud.Tests;

public class MonthlyReportCsvTests
{
    private static DashboardMetrics October()
    {
        var start = Utc(2026, 10, 5, 9);
        var tickets = new[] { NewTicket(start, Priority.ALTA, responded: start.AddMinutes(90), resolved: start.AddHours(5)) };
        return new MetricsCalculator(Madrid).Calculate(tickets, new YearMonth(2026, 10), Utc(2026, 11, 15));
    }

    [Fact]
    public void Usa_punto_y_coma_y_coma_decimal_para_Excel_en_espanol()
    {
        var csv = MonthlyReportCsv.Render(October());

        Assert.StartsWith("Informe mensual de soporte;2026-10\n", csv);
        Assert.Contains("Tickets creados;1\n", csv);
        Assert.Contains("Tiempo medio de primera respuesta (h);1,5\n", csv);
        Assert.Contains("Alta;1;1;1,5;4,0;5,0;24,0;100,0;100,0\n", csv);
    }

    [Fact]
    public void Los_valores_sin_datos_quedan_vacios()
    {
        var csv = MonthlyReportCsv.Render(October());

        // Ningún ticket crítico: sin tiempos ni porcentajes
        Assert.Contains("Crítica;0;0;;1,0;;4,0;;\n", csv);
    }

    [Fact]
    public void Empieza_por_el_BOM_de_UTF8_para_que_Excel_lea_las_tildes()
    {
        var bytes = MonthlyReportCsv.ToBytes(October());

        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes[..3]);
    }

    [Fact]
    public void El_nombre_del_fichero_lleva_el_mes()
    {
        Assert.Equal("informe-soportesalud-2026-10.csv", MonthlyReportCsv.FileName(October()));
    }
}
