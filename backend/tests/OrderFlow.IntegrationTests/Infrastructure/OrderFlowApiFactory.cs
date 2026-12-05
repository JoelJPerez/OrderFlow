using System.Globalization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Testcontainers.PostgreSql;

namespace OrderFlow.IntegrationTests.Infrastructure;

/// <summary>
/// La API real (Program) sobre un PostgreSQL efímero en Docker, con las migraciones reales.
/// Un solo contenedor por corrida: cada test registra sus propios tenants, así que el
/// aislamiento por tenant también aísla los tests entre sí y no hace falta limpiar la base.
/// </summary>
public sealed class OrderFlowApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // Misma imagen que docker-compose.dev.yml
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();

    public OrderFlowApiFactory()
    {
        // El servidor de pruebas corre con cultura en inglés, como un contenedor Linux: los
        // tests comprueban que la API responde en español sin depender de la máquina.
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("en-US");
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en-US");
    }

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        // Arranca el host (aplica las migraciones) y verifica que apunta al contenedor,
        // nunca a la base de desarrollo, antes de que un test escriba algo.
        var configuration = Services.GetRequiredService<IConfiguration>();
        var environment = Services.GetRequiredService<IHostEnvironment>();

        if (configuration.GetConnectionString("DefaultConnection") != _postgres.GetConnectionString() ||
            !environment.IsEnvironment("Testing"))
        {
            throw new InvalidOperationException("La API de pruebas no está usando el contenedor de Testcontainers.");
        }
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
        await _postgres.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // Fuentes en memoria: se agregan al final, así que ganan sobre cualquier appsettings
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = _postgres.GetConnectionString(),
            ["Jwt:Secret"] = "integration-tests-secret-with-at-least-32-characters",
            ["Jwt:Issuer"] = "OrderFlow.API",
            ["Jwt:Audience"] = "OrderFlow.Client",
            ["Database:MigrateOnStartup"] = "true",
            ["Database:SeedDemoData"] = "false",
            ["Logging:LogLevel:Default"] = "Warning",
            // En una base nueva EF registra como error la consulta inicial al historial de migraciones
            ["Logging:LogLevel:Microsoft.EntityFrameworkCore.Database.Command"] = "None"
        }));
    }
}
