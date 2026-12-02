namespace SoporteSalud.Web.Domain;

/// <summary>El ticket no existe (ORA-20001). En la web es una página 404; en la API, un 404 en formato RFC 9457.</summary>
public sealed class TicketNotFoundException(string message) : Exception(message);

/// <summary>
/// El cambio no se puede hacer: no está permitido en el estado actual (ORA-20002)
/// u otra persona ha modificado el ticket mientras tanto (ORA-20003). En la API es un 409.
/// </summary>
public sealed class TicketConflictException(string message) : Exception(message);

/// <summary>Los datos no son válidos (ORA-20004). En la API es un 400.</summary>
public sealed class InvalidTicketDataException(string message) : Exception(message);
