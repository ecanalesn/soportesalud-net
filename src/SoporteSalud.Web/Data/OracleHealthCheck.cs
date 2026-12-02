using Microsoft.Extensions.Diagnostics.HealthChecks;
using Oracle.ManagedDataAccess.Client;

namespace SoporteSalud.Web.Data;

/// <summary>GET /health: comprueba que la base de datos responde y que el paquete pkg_tickets es válido.</summary>
public sealed class OracleHealthCheck(string connectionString) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        try
        {
            await using var connection = new OracleConnection(connectionString);
            await connection.OpenAsync(ct);
            await using var command = connection.CreateCommand();
            command.CommandText =
                "SELECT COUNT(*) FROM user_objects WHERE object_name = 'PKG_TICKETS' AND status = 'VALID'";
            var validObjects = Convert.ToInt32(await command.ExecuteScalarAsync(ct));
            // Especificación y cuerpo del paquete
            return validObjects == 2
                ? HealthCheckResult.Healthy("Oracle responde y pkg_tickets es válido")
                : HealthCheckResult.Unhealthy("Oracle responde, pero pkg_tickets no está instalado o no compila");
        }
        catch (OracleException e)
        {
            return HealthCheckResult.Unhealthy("No se puede conectar con Oracle", e);
        }
    }
}
