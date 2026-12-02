using SoporteSalud.Web.Domain;
using static SoporteSalud.Tests.TestData;

namespace SoporteSalud.Tests;

public class TicketTests
{
    private static readonly DateTime Created = Utc(2026, 10, 5, 9);

    [Fact]
    public void Los_plazos_salen_de_la_prioridad()
    {
        var ticket = NewTicket(Created, Priority.ALTA);

        Assert.Equal(Created.AddHours(4), ticket.ResponseDeadline);
        Assert.Equal(Created.AddHours(24), ticket.ResolutionDeadline);
    }

    [Fact]
    public void Un_ticket_sin_respuesta_esta_en_plazo_hasta_que_vence()
    {
        var ticket = NewTicket(Created, Priority.CRITICA);

        Assert.True(ticket.ResponseSlaMet(Created.AddMinutes(59)));
        Assert.True(ticket.ResponseSlaMet(Created.AddHours(1)));
        Assert.False(ticket.ResponseSlaMet(Created.AddHours(1).AddSeconds(1)));
    }

    [Fact]
    public void Una_vez_respondido_cuenta_cuando_se_respondio_no_ahora()
    {
        var ticket = NewTicket(Created, Priority.CRITICA, responded: Created.AddMinutes(30));

        Assert.True(ticket.ResponseSlaMet(Created.AddDays(30)));
        Assert.Equal(TimeSpan.FromMinutes(30), ticket.ResponseTime);
        Assert.Null(ticket.ResolutionTime);
    }

    [Theory]
    [InlineData(Status.ABIERTO, true, true, false)]
    [InlineData(Status.EN_CURSO, false, true, false)]
    [InlineData(Status.RESUELTO, false, false, true)]
    public void Acciones_disponibles_segun_el_estado(Status status, bool canStart, bool canResolve, bool canReopen)
    {
        var ticket = new Ticket
        {
            Id = 1, Title = "T", Requester = "R", Category = Category.OTROS, Priority = Priority.MEDIA,
            Status = status, CreatedAt = Created
        };

        Assert.Equal(canStart, ticket.CanStart);
        Assert.Equal(canResolve, ticket.CanResolve);
        Assert.Equal(canReopen, ticket.CanReopen);
    }
}
