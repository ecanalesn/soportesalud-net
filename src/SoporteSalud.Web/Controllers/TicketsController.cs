using Microsoft.AspNetCore.Mvc;
using SoporteSalud.Web.Data;
using SoporteSalud.Web.Domain;
using SoporteSalud.Web.Presentation;

namespace SoporteSalud.Web.Controllers;

/// <summary>Pantallas de tickets: listado con filtros, alta y detalle con los cambios de estado.</summary>
[Route("tickets")]
[AutoValidateAntiforgeryToken]
public sealed class TicketsController(ITicketRepository tickets) : Controller
{
    internal const int PageSize = 20;

    [HttpGet("")]
    public async Task<IActionResult> Index(Status? status, Priority? priority, string? q, int page = 0,
                                           CancellationToken ct = default)
    {
        var result = await tickets.SearchAsync(status, priority, q, page, PageSize, ct);
        return View(new TicketListViewModel(result, status, priority, q));
    }

    [HttpGet("new")]
    public IActionResult New() => View("Form", new TicketForm());

    [HttpPost("")]
    public async Task<IActionResult> Create(TicketForm form, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return View("Form", form);
        }
        long id;
        try
        {
            id = await tickets.CreateAsync(form, ct);
        }
        catch (InvalidTicketDataException e)
        {
            // pkg_tickets vuelve a validar: si rechaza algo, se muestra en el formulario
            ModelState.AddModelError(string.Empty, e.Message);
            return View("Form", form);
        }
        TempData["Success"] = $"Ticket #{id} creado";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Details(long id, CancellationToken ct) => View(await tickets.GetAsync(id, ct));

    // Cada formulario envía la versión del ticket que vio el usuario (bloqueo optimista)

    [HttpPost("{id:long}/start")]
    public Task<IActionResult> Start(long id, string? assignee, long version, CancellationToken ct) =>
        ChangeAsync(id, "Ticket en curso", () => tickets.StartAsync(id, assignee, version, ct));

    [HttpPost("{id:long}/resolve")]
    public Task<IActionResult> Resolve(long id, long version, CancellationToken ct) =>
        ChangeAsync(id, "Ticket resuelto", () => tickets.ResolveAsync(id, version, ct));

    [HttpPost("{id:long}/reopen")]
    public Task<IActionResult> Reopen(long id, long version, CancellationToken ct) =>
        ChangeAsync(id, "Ticket reabierto", () => tickets.ReopenAsync(id, version, ct));

    /// <summary>Hace el cambio y vuelve al detalle con un mensaje de éxito o de error (patrón Post/Redirect/Get).</summary>
    private async Task<IActionResult> ChangeAsync(long id, string successMessage, Func<Task> change)
    {
        try
        {
            await change();
            TempData["Success"] = successMessage;
        }
        catch (Exception e) when (e is TicketConflictException or InvalidTicketDataException)
        {
            TempData["Error"] = e.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }
}
