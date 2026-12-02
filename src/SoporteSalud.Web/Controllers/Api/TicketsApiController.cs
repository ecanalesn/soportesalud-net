using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using SoporteSalud.Web.Data;
using SoporteSalud.Web.Domain;

namespace SoporteSalud.Web.Controllers.Api;

/// <summary>Representación JSON de un ticket.</summary>
public sealed record TicketResponse(
    long Id,
    long Version,
    string Title,
    string Description,
    string Requester,
    Category Category,
    Priority Priority,
    Status Status,
    string? Assignee,
    DateTime CreatedAt,
    DateTime? FirstResponseAt,
    DateTime? ResolvedAt,
    long? ResponseMinutes,
    long? ResolutionMinutes,
    DateTime ResponseDeadline,
    DateTime ResolutionDeadline)
{
    public static TicketResponse From(Ticket t) => new(
        t.Id, t.Version, t.Title, t.Description, t.Requester, t.Category, t.Priority, t.Status, t.Assignee,
        t.CreatedAt, t.FirstResponseAt, t.ResolvedAt,
        (long?)t.ResponseTime?.TotalMinutes, (long?)t.ResolutionTime?.TotalMinutes,
        t.ResponseDeadline, t.ResolutionDeadline);
}

public sealed record TicketPageResponse(IReadOnlyList<TicketResponse> Content, int Page, int Size, int TotalElements, int TotalPages);

/// <param name="Version">Opcional: si se envía y otra persona ha cambiado el ticket, la respuesta es 409.</param>
public sealed record StartRequest([Required, StringLength(Ticket.PersonMax)] string Assignee, long? Version = null);

/// <summary>
/// API REST de tickets. Los errores salen en formato RFC 9457 (ver DomainExceptionFilter).
/// <code>
/// GET  /api/tickets?status=&amp;priority=&amp;q=&amp;page=&amp;size=
/// GET  /api/tickets/{id}
/// POST /api/tickets                 → 201 Created + Location
/// POST /api/tickets/{id}/start      {"assignee": "…"}
/// POST /api/tickets/{id}/resolve?version=   (version opcional, para el bloqueo optimista)
/// POST /api/tickets/{id}/reopen?version=
/// </code>
/// </summary>
[ApiController]
[Route("api/tickets")]
public sealed class TicketsApiController(ITicketRepository tickets) : ControllerBase
{
    private const int MaxPageSize = 100;

    [HttpGet]
    public async Task<TicketPageResponse> List(Status? status, Priority? priority, string? q, int page = 0, int size = 20,
                                               CancellationToken ct = default)
    {
        var result = await tickets.SearchAsync(status, priority, q, page, Math.Clamp(size, 1, MaxPageSize), ct);
        return new TicketPageResponse(result.Items.Select(TicketResponse.From).ToList(),
            result.Page, result.Size, result.Total, result.TotalPages);
    }

    [HttpGet("{id:long}")]
    public async Task<TicketResponse> Get(long id, CancellationToken ct) => TicketResponse.From(await tickets.GetAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<TicketResponse>> Create(TicketForm form, CancellationToken ct)
    {
        long id = await tickets.CreateAsync(form, ct);
        return CreatedAtAction(nameof(Get), new { id }, await Get(id, ct));
    }

    [HttpPost("{id:long}/start")]
    public async Task<TicketResponse> Start(long id, StartRequest request, CancellationToken ct)
    {
        await tickets.StartAsync(id, request.Assignee, request.Version, ct);
        return await Get(id, ct);
    }

    [HttpPost("{id:long}/resolve")]
    public async Task<TicketResponse> Resolve(long id, long? version, CancellationToken ct)
    {
        await tickets.ResolveAsync(id, version, ct);
        return await Get(id, ct);
    }

    [HttpPost("{id:long}/reopen")]
    public async Task<TicketResponse> Reopen(long id, long? version, CancellationToken ct)
    {
        await tickets.ReopenAsync(id, version, ct);
        return await Get(id, ct);
    }
}
