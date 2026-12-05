using System.Globalization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Testcontainers.MsSql;
using Testcontainers.PostgreSql;

namespace OrderFlow.IntegrationTests.Infrastructure;

/// <summary>
/// La API real (Program) sobre un PostgreSQL y un SQL Server efímeros en Docker, con las
/// migraciones reales.
/// Un solo contenedor por corrida: cada test registra sus propios tenants, así que el
/// aislamiento por tenant también aísla los tests entre sí y no hace falta limpiar la base.
/// </summary>
public sealed class OrderFlowApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // Misma imagen que docker-compose.dev.yml
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();
    private readonly MsSqlContainer _sqlServer =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-CU27-ubuntu-22.04").Build();

    /// <summary>Cadena de la base de reporting (el contenedor trae solo master).</summary>
    public string ReportingConnectionString => new SqlConnectionStringBuilder(_sqlServer.GetConnectionString())
    {
        InitialCatalog = "orderflow_reporting",
        ApplicationName = "OrderFlow.API"
    }.ConnectionString;

    public OrderFlowApiFactory()
    {
        // El servidor de pruebas corre con cultura en inglés, como un contenedor Linux: los
        // tests comprueban que la API responde en español sin depender de la máquina.
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("en-US");
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en-US");
    }

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _sqlServer.StartAsync());

        // Arranca el host (aplica las migraciones) y verifica que apunta al contenedor,
        // nunca a las bases de desarrollo, antes de que un test escriba algo.
        var configuration = Services.GetRequiredService<IConfiguration>();
        var environment = Services.GetRequiredService<IHostEnvironment>();

        if (configuration.GetConnectionString("DefaultConnection") != _postgres.GetConnectionString() ||
            configuration.GetConnectionString("Reporting") != ReportingConnectionString ||
            !environment.IsEnvironment("Testing"))
        {
            throw new InvalidOperationException("La API de pruebas no está usando el contenedor de Testcontainers.");
        }
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
        await Task.WhenAll(_postgres.DisposeAsync().AsTask(), _sqlServer.DisposeAsync().AsTask());
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // Fuentes en memoria: se agregan al final, así que ganan sobre cualquier appsettings
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = _postgres.GetConnectionString(),
            ["ConnectionStrings:Reporting"] = ReportingConnectionString,
            ["Jwt:Secret"] = "integration-tests-secret-with-at-least-32-characters",
            ["Jwt:Issuer"] = "OrderFlow.API",
            ["Jwt:Audience"] = "OrderFlow.Client",
            ["Database:MigrateOnStartup"] = "true",
            ["Database:SeedDemoData"] = "false",
            // Sin timer: los tests sincronizan a mano y comprueban cada corrida
            ["Reporting:Sync:Enabled"] = "false",
            // CORS por configuración en cualquier entorno: un solo origen permitido
            ["Cors:AllowedOrigins:0"] = HostingTests.AllowedOrigin,
            ["Logging:LogLevel:Default"] = "Warning",
            // En una base nueva EF registra como error la consulta inicial al historial de migraciones
            ["Logging:LogLevel:Microsoft.EntityFrameworkCore.Database.Command"] = "None"
        }));
    }
}
