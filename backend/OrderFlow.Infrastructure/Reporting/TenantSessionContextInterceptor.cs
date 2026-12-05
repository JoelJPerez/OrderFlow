using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace OrderFlow.Infrastructure.Reporting;

/// <summary>
/// Al abrir cada conexión de <see cref="ReportingDbContext"/>, fija el tenant de la petición
/// en SESSION_CONTEXT('TenantId') como solo lectura. La política de Row-Level Security filtra
/// con ese valor, así que una consulta que olvide el filtro de EF (o SQL escrito a mano)
/// igual ve solo su tenant. Sin tenant no se fija nada y la base devuelve cero filas.
/// El pool limpia el contexto de sesión (sp_reset_connection) antes de reutilizar la conexión.
/// </summary>
public sealed class TenantSessionContextInterceptor : DbConnectionInterceptor
{
    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        if (TenantOf(eventData) is not { } tenantId) return;

        using var command = SetTenantCommand(connection, tenantId);
        command.ExecuteNonQuery();
    }

    public override async Task ConnectionOpenedAsync(
        DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        if (TenantOf(eventData) is not { } tenantId) return;

        await using var command = SetTenantCommand(connection, tenantId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static Guid? TenantOf(ConnectionEndEventData eventData) =>
        (eventData.Context as ReportingDbContext)?.TenantId;

    private static DbCommand SetTenantCommand(DbConnection connection, Guid tenantId)
    {
        var command = connection.CreateCommand();
        command.CommandText =
            "EXEC sys.sp_set_session_context @key = N'TenantId', @value = @tenantId, @read_only = 1;";

        var parameter = command.CreateParameter();
        parameter.ParameterName = "@tenantId";
        parameter.DbType = DbType.Guid;
        parameter.Value = tenantId;
        command.Parameters.Add(parameter);

        return command;
    }
}
