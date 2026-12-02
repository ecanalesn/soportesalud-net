namespace SoporteSalud.Web.Domain;

/// <summary>
/// Ticket de soporte tal como está en la base de datos. Es de solo lectura: los cambios de estado
/// los hace el paquete PL/SQL <c>pkg_tickets</c>, que es quien aplica las reglas.
/// Aquí solo se calculan los plazos de SLA para mostrarlos. Todas las fechas van en UTC.
/// </summary>
public sealed class Ticket
{
    public const int TitleMax = 120;
    public const int DescriptionMax = 2000;
    public const int PersonMax = 80;

    public required long Id { get; init; }

    /// <summary>Versión para el bloqueo optimista: se envía al hacer un cambio de estado.</summary>
    public long Version { get; init; }

    public required string Title { get; init; }
    public string Description { get; init; } = "";
    public required string Requester { get; init; }
    public required Category Category { get; init; }
    public required Priority Priority { get; init; }
    public required Status Status { get; init; }
    public string? Assignee { get; init; }
    public required DateTime CreatedAt { get; init; }
    public DateTime? FirstResponseAt { get; init; }
    public DateTime? ResolvedAt { get; init; }

    public TimeSpan? ResponseTime => FirstResponseAt - CreatedAt;

    public TimeSpan? ResolutionTime => ResolvedAt - CreatedAt;

    public DateTime ResponseDeadline => CreatedAt + Priority.ResponseTarget();

    public DateTime ResolutionDeadline => CreatedAt + Priority.ResolutionTarget();

    /// <summary>¿Se respondió (o, si sigue sin respuesta, se está todavía) dentro del objetivo?</summary>
    public bool ResponseSlaMet(DateTime now) => (FirstResponseAt ?? now) <= ResponseDeadline;

    /// <summary>¿Se resolvió (o, si sigue pendiente, se está todavía) dentro del objetivo?</summary>
    public bool ResolutionSlaMet(DateTime now) => (ResolvedAt ?? now) <= ResolutionDeadline;

    // Qué botones se muestran. La comprobación de verdad la hace pkg_tickets.
    public bool CanStart => Status == Status.ABIERTO;

    public bool CanResolve => Status != Status.RESUELTO;

    public bool CanReopen => Status == Status.RESUELTO;
}
