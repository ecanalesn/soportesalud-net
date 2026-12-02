using SoporteSalud.Web.Domain;

namespace SoporteSalud.Web.Data;

/// <summary>Una página del listado. <see cref="Page"/> empieza en 0.</summary>
public sealed record TicketPage(IReadOnlyList<Ticket> Items, int Page, int Size, int Total)
{
    public int TotalPages => Total == 0 ? 0 : (Total + Size - 1) / Size;
    public bool IsFirst => Page == 0;
    public bool IsLast => Page >= TotalPages - 1;
}

/// <summary>
/// Acceso a los tickets. Cada método llama a un procedimiento del paquete PL/SQL <c>pkg_tickets</c>.
/// Los errores de negocio llegan como <see cref="TicketNotFoundException"/>,
/// <see cref="TicketConflictException"/> o <see cref="InvalidTicketDataException"/>.
/// </summary>
public interface ITicketRepository
{
    Task<long> CreateAsync(TicketForm form, CancellationToken ct = default);

    Task<Ticket> GetAsync(long id, CancellationToken ct = default);

    Task<TicketPage> SearchAsync(Status? status, Priority? priority, string? text, int page, int size,
                                 CancellationToken ct = default);

    /// <param name="version">La versión que vio el usuario; null para no comprobarla.</param>
    Task StartAsync(long id, string? assignee, long? version = null, CancellationToken ct = default);

    Task ResolveAsync(long id, long? version = null, CancellationToken ct = default);

    Task ReopenAsync(long id, long? version = null, CancellationToken ct = default);

    /// <summary>Tickets con actividad en [from, to): los que necesita el panel de un mes.</summary>
    Task<IReadOnlyList<Ticket>> FindActiveBetweenAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);
}
