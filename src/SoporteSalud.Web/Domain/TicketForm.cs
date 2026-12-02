using System.ComponentModel.DataAnnotations;

namespace SoporteSalud.Web.Domain;

/// <summary>
/// Datos de alta de un ticket: los usan el formulario web y la API (POST /api/tickets).
/// Se validan aquí para dar mensajes claros en el formulario, y otra vez en pkg_tickets.crear.
/// </summary>
public sealed class TicketForm
{
    [Required(ErrorMessage = "Indica un título")]
    [StringLength(Ticket.TitleMax, ErrorMessage = "Máximo {1} caracteres")]
    public string? Title { get; set; }

    [StringLength(Ticket.DescriptionMax, ErrorMessage = "Máximo {1} caracteres")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Indica quién lo solicita")]
    [StringLength(Ticket.PersonMax, ErrorMessage = "Máximo {1} caracteres")]
    public string? Requester { get; set; }

    [Required(ErrorMessage = "Elige un área")]
    public Category? Category { get; set; }

    [Required(ErrorMessage = "Elige una prioridad")]
    public Priority? Priority { get; set; } = Domain.Priority.MEDIA;
}
