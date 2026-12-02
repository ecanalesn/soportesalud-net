using System.Data;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using SoporteSalud.Web.Domain;

namespace SoporteSalud.Web.Data;

/// <summary>
/// Implementación con ODP.NET: cada método ejecuta un procedimiento de <c>pkg_tickets</c>.
/// Las consultas devuelven un SYS_REFCURSOR que se lee con un OracleDataReader.
/// Sin transacción explícita, ODP.NET confirma cada llamada (autocommit), que aquí es lo que se quiere:
/// cada procedimiento es un caso de uso completo.
/// </summary>
public sealed class OracleTicketRepository(string connectionString) : ITicketRepository
{
    public Task<long> CreateAsync(TicketForm form, CancellationToken ct = default) =>
        CallAsync<long>("pkg_tickets.crear", ct, p =>
        {
            p.In("p_titulo", OracleDbType.Varchar2, form.Title);
            p.In("p_descripcion", OracleDbType.Varchar2, form.Description);
            p.In("p_solicitante", OracleDbType.Varchar2, form.Requester);
            p.In("p_area", OracleDbType.Varchar2, form.Category?.ToString());
            p.In("p_prioridad", OracleDbType.Varchar2, form.Priority?.ToString());
            var id = p.Add("p_id", OracleDbType.Decimal, ParameterDirection.Output);
            return _ => Task.FromResult(ToLong(id.Value));
        });

    public Task<Ticket> GetAsync(long id, CancellationToken ct = default) =>
        CallAsync<Ticket>("pkg_tickets.obtener", ct, p =>
        {
            p.In("p_id", OracleDbType.Int64, id);
            var cursor = p.Add("p_ticket", OracleDbType.RefCursor, ParameterDirection.Output);
            return async token => (await ReadTicketsAsync(cursor, token)).Single();
        });

    public Task<TicketPage> SearchAsync(Status? status, Priority? priority, string? text, int page, int size,
                                        CancellationToken ct = default) =>
        CallAsync<TicketPage>("pkg_tickets.buscar", ct, p =>
        {
            p.In("p_estado", OracleDbType.Varchar2, status?.ToString());
            p.In("p_prioridad", OracleDbType.Varchar2, priority?.ToString());
            p.In("p_texto", OracleDbType.Varchar2, string.IsNullOrWhiteSpace(text) ? null : text.Trim());
            p.In("p_pagina", OracleDbType.Int32, Math.Max(page, 0));
            p.In("p_tamano", OracleDbType.Int32, size);
            var total = p.Add("p_total", OracleDbType.Decimal, ParameterDirection.Output);
            var cursor = p.Add("p_tickets", OracleDbType.RefCursor, ParameterDirection.Output);
            return async token => new TicketPage(
                await ReadTicketsAsync(cursor, token), Math.Max(page, 0), size, (int)ToLong(total.Value));
        });

    public Task StartAsync(long id, string? assignee, long? version = null, CancellationToken ct = default) =>
        CallAsync<bool>("pkg_tickets.iniciar", ct, p =>
        {
            p.In("p_id", OracleDbType.Int64, id);
            p.In("p_tecnico", OracleDbType.Varchar2, assignee);
            p.In("p_version", OracleDbType.Int64, version);
            return NoResult;
        });

    public Task ResolveAsync(long id, long? version = null, CancellationToken ct = default) =>
        CallAsync<bool>("pkg_tickets.resolver", ct, p =>
        {
            p.In("p_id", OracleDbType.Int64, id);
            p.In("p_version", OracleDbType.Int64, version);
            return NoResult;
        });

    public Task ReopenAsync(long id, long? version = null, CancellationToken ct = default) =>
        CallAsync<bool>("pkg_tickets.reabrir", ct, p =>
        {
            p.In("p_id", OracleDbType.Int64, id);
            p.In("p_version", OracleDbType.Int64, version);
            return NoResult;
        });

    public Task<IReadOnlyList<Ticket>> FindActiveBetweenAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) =>
        CallAsync<IReadOnlyList<Ticket>>("pkg_tickets.activos_entre", ct, p =>
        {
            p.In("p_desde", OracleDbType.TimeStamp, fromUtc);
            p.In("p_hasta", OracleDbType.TimeStamp, toUtc);
            var cursor = p.Add("p_tickets", OracleDbType.RefCursor, ParameterDirection.Output);
            return async token => (IReadOnlyList<Ticket>)await ReadTicketsAsync(cursor, token);
        });

    // ------------------------------------------------------------------ infraestructura

    private static readonly Func<CancellationToken, Task<bool>> NoResult = _ => Task.FromResult(true);

    /// <summary>
    /// Abre la conexión (del pool de ODP.NET), ejecuta el procedimiento y lee el resultado.
    /// <paramref name="bind"/> añade los parámetros y devuelve cómo leer el resultado
    /// una vez ejecutado, con la conexión todavía abierta (el REF CURSOR se lee de ella).
    /// </summary>
    private async Task<T> CallAsync<T>(string procedure, CancellationToken ct,
                                       Func<OracleParameterCollection, Func<CancellationToken, Task<T>>> bind)
    {
        await using var connection = new OracleConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = procedure;
        command.CommandType = CommandType.StoredProcedure;
        // Por defecto ODP.NET asocia los parámetros por posición; por nombre es más seguro
        command.BindByName = true;
        var read = bind(command.Parameters);
        try
        {
            await command.ExecuteNonQueryAsync(ct);
            return await read(ct);
        }
        catch (OracleException e) when (OracleErrors.Translate(e.Number, e.Message) is { } businessError)
        {
            throw businessError;
        }
    }

    private static async Task<List<Ticket>> ReadTicketsAsync(OracleParameter cursorParameter, CancellationToken ct)
    {
        using var cursor = (OracleRefCursor)cursorParameter.Value;
        using var reader = cursor.GetDataReader();
        var tickets = new List<Ticket>();
        while (await reader.ReadAsync(ct))
        {
            tickets.Add(Map(reader));
        }
        return tickets;
    }

    private static Ticket Map(OracleDataReader r) => new()
    {
        Id = r.GetInt64(r.GetOrdinal("ID")),
        Version = r.GetInt64(r.GetOrdinal("VERSION")),
        Title = r.GetString(r.GetOrdinal("TITULO")),
        Description = StringOrNull(r, "DESCRIPCION") ?? "",
        Requester = r.GetString(r.GetOrdinal("SOLICITANTE")),
        Category = Enum.Parse<Category>(r.GetString(r.GetOrdinal("AREA"))),
        Priority = Enum.Parse<Priority>(r.GetString(r.GetOrdinal("PRIORIDAD"))),
        Status = Enum.Parse<Status>(r.GetString(r.GetOrdinal("ESTADO"))),
        Assignee = StringOrNull(r, "TECNICO"),
        CreatedAt = AsUtc(r.GetDateTime(r.GetOrdinal("CREADO_EN"))),
        FirstResponseAt = DateTimeOrNull(r, "PRIMERA_RESPUESTA_EN"),
        ResolvedAt = DateTimeOrNull(r, "RESUELTO_EN")
    };

    private static string? StringOrNull(OracleDataReader r, string column)
    {
        int i = r.GetOrdinal(column);
        return r.IsDBNull(i) ? null : r.GetString(i);
    }

    private static DateTime? DateTimeOrNull(OracleDataReader r, string column)
    {
        int i = r.GetOrdinal(column);
        return r.IsDBNull(i) ? null : AsUtc(r.GetDateTime(i));
    }

    /// <summary>Las columnas TIMESTAMP no llevan zona: la base de datos guarda UTC y aquí se marca como tal.</summary>
    private static DateTime AsUtc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);

    /// <summary>Los parámetros NUMBER de salida llegan como OracleDecimal.</summary>
    private static long ToLong(object value) => value switch
    {
        OracleDecimal d => d.ToInt64(),
        IConvertible c => c.ToInt64(null),
        _ => throw new InvalidCastException($"No se puede convertir {value.GetType()} a número")
    };
}

internal static class OracleParameterCollectionExtensions
{
    /// <summary>Parámetro de entrada; null se envía como NULL de la base de datos.</summary>
    public static void In(this OracleParameterCollection parameters, string name, OracleDbType type, object? value) =>
        parameters.Add(name, type).Value = value ?? DBNull.Value;
}
