using SoporteSalud.Web.Domain;
using SoporteSalud.Web.Presentation;
using static SoporteSalud.Tests.TestData;

namespace SoporteSalud.Tests;

public class FormattingTests
{
    private readonly ViewFormatter _fmt = new(new FixedTimeProvider(Utc(2026, 10, 10, 12)), Madrid);

    [Fact]
    public void Las_fechas_se_muestran_en_hora_de_Madrid()
    {
        Assert.Equal("05/10/2026 11:00", _fmt.DateTime(Utc(2026, 10, 5, 9)));
        Assert.Equal("—", _fmt.DateTime(null));
    }

    [Theory]
    [InlineData(45, "45 min")]
    [InlineData(60, "1 h")]
    [InlineData(200, "3 h 20 min")]
    [InlineData(24 * 60, "1 d")]
    [InlineData((2 * 24 + 5) * 60 + 10, "2 d 5 h")]
    public void Duraciones_legibles(int minutes, string expected)
    {
        Assert.Equal(expected, _fmt.Duration(TimeSpan.FromMinutes(minutes)));
    }

    [Fact]
    public void Horas_y_porcentajes_con_coma_decimal()
    {
        Assert.Equal("4,5 h", _fmt.Hours(4.5));
        Assert.Equal("95,0 %", _fmt.Percent(95));
        Assert.Equal("—", _fmt.Hours(null));
    }

    [Fact]
    public void Nombre_del_mes_en_espanol()
    {
        Assert.Equal("Octubre 2026", _fmt.Month(new YearMonth(2026, 10)));
    }

    [Theory]
    [InlineData("2026-10", true)]
    [InlineData("2026-13", false)]
    [InlineData("octubre", false)]
    [InlineData(null, false)]
    public void Lee_el_mes_del_formato_AAAA_MM(string? text, bool valid)
    {
        Assert.Equal(valid, YearMonth.TryParse(text, out var month));
        if (valid)
        {
            Assert.Equal(new YearMonth(2026, 10), month);
            Assert.Equal("2026-10", month.ToString());
            Assert.Equal(new YearMonth(2027, 1), month.AddMonths(3));
        }
    }
}
