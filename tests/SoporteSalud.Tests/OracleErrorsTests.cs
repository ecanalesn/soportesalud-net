using SoporteSalud.Web.Data;
using SoporteSalud.Web.Domain;

namespace SoporteSalud.Tests;

public class OracleErrorsTests
{
    // Así llega el mensaje de un RAISE_APPLICATION_ERROR: el texto y, detrás, la pila de llamadas
    private const string Message =
        "ORA-20002: El ticket #7 ya está resuelto\nORA-06512: at \"SOPORTE.PKG_TICKETS\", line 112\nORA-06512: at line 1";

    [Fact]
    public void Se_queda_solo_con_el_texto_del_error()
    {
        Assert.Equal("El ticket #7 ya está resuelto", OracleErrors.UserMessage(Message));
    }

    [Theory]
    [InlineData(20001, typeof(TicketNotFoundException))]
    [InlineData(20002, typeof(TicketConflictException))]
    [InlineData(20003, typeof(TicketConflictException))]
    [InlineData(20004, typeof(InvalidTicketDataException))]
    public void Traduce_cada_codigo_de_negocio(int number, Type expected)
    {
        var exception = OracleErrors.Translate(number, Message);

        Assert.IsType(expected, exception);
        Assert.Equal("El ticket #7 ya está resuelto", exception!.Message);
    }

    [Fact]
    public void Los_demas_errores_de_Oracle_no_se_traducen()
    {
        // ORA-12541: no hay listener. Es un fallo técnico, no de negocio: debe llegar tal cual
        Assert.Null(OracleErrors.Translate(12541, "ORA-12541: Cannot connect. No listener at host localhost port 1521."));
    }
}
