using SoporteSalud.Web.Domain;

namespace SoporteSalud.Tests;

/// <summary>Tickets y fechas fijas para las pruebas. Todas las fechas, en UTC.</summary>
internal static class TestData
{
    public static readonly TimeZoneInfo Madrid = TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid");

    public static DateTime Utc(int year, int month, int day, int hour = 0, int minute = 0) =>
        new(year, month, day, hour, minute, 0, DateTimeKind.Utc);

    private static long _nextId = 1;

    public static Ticket NewTicket(DateTime created, Priority priority = Priority.MEDIA, Category category = Category.OTROS,
                                DateTime? responded = null, DateTime? resolved = null) => new()
    {
        Id = Interlocked.Increment(ref _nextId),
        Title = "Ticket de prueba",
        Requester = "Dra. Prueba",
        Category = category,
        Priority = priority,
        Status = resolved is not null ? Status.RESUELTO : responded is not null ? Status.EN_CURSO : Status.ABIERTO,
        CreatedAt = created,
        FirstResponseAt = responded,
        ResolvedAt = resolved
    };
}

/// <summary>Un reloj parado en un instante fijo.</summary>
internal sealed class FixedTimeProvider(DateTime utcNow) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(utcNow, TimeSpan.Zero);
}
