using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Application.Common.Interfaces;
using OrderFlow.Application.Features.Auth.GetCurrentUser;
using OrderFlow.Infrastructure.Persistence;
using OrderFlow.Infrastructure.Reporting;
using OrderFlow.Infrastructure.Reporting.Sync;

namespace OrderFlow.IntegrationTests.Infrastructure;

/// <summary>Acceso directo a las dos bases y al sync, para preparar y comprobar escenarios.</summary>
public static class ReportingTestExtensions
{
    /// <summary>Una corrida del sync, como la haría el worker (apagado en los tests).</summary>
    public static Task<SyncResult> SyncReportingAsync(this OrderFlowApiFactory factory) =>
        factory.Services.GetRequiredService<ReportingSynchronizer>().SyncAsync();

    /// <summary>
    /// El almacén visto como lo ve la API para ese tenant: filtro de EF más RLS, con el mismo
    /// interceptor que fija SESSION_CONTEXT.
    /// </summary>
    public static ReportingDbContext ReportingFor(this OrderFlowApiFactory factory, Guid tenantId)
    {
        var options = new DbContextOptionsBuilder<ReportingDbContext>()
            .UseSqlServer(factory.ReportingConnectionString)
            .AddInterceptors(new TenantSessionContextInterceptor())
            .Options;

        return new ReportingDbContext(options, new FixedTenant(tenantId));
    }

    /// <summary>SQL directo en SQL Server; opcionalmente con un tenant en SESSION_CONTEXT.</summary>
    public static async Task<int> ReportingCountAsync(
        this OrderFlowApiFactory factory, string sql, Guid? sessionTenant = null, params (string Name, object Value)[] parameters)
    {
        await using var connection = new SqlConnection(factory.ReportingConnectionString);
        await connection.OpenAsync();

        if (sessionTenant is { } tenantId)
        {
            await using var set = new SqlCommand(
                "EXEC sys.sp_set_session_context @key = N'TenantId', @value = @tenantId, @read_only = 1;", connection);
            set.Parameters.AddWithValue("@tenantId", tenantId);
            await set.ExecuteNonQueryAsync();
        }

        await using var command = new SqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value);

        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    /// <summary>SQL directo en PostgreSQL, para fijar fechas que la API siempre pone en "ahora".</summary>
    public static async Task ExecutePostgresAsync(this OrderFlowApiFactory factory, FormattableString sql)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.ExecuteSqlInterpolatedAsync(sql);
    }

    public static async Task<Guid> GetTenantIdAsync(this TestTenant tenant) =>
        (await tenant.Admin.GetJsonAsync<CurrentUserDto>("/api/auth/me")).TenantId;

    private sealed class FixedTenant(Guid tenantId) : ITenantProvider
    {
        public Guid? TenantId => tenantId;
    }
}
