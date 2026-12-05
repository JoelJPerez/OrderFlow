using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using OrderFlow.Infrastructure.Persistence.Seed;
using OrderFlow.Infrastructure.Reporting;

namespace OrderFlow.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    /// <summary>
    /// Aplica migraciones pendientes y/o carga datos demo al arrancar. Pensado para
    /// desarrollo: con varias instancias en producción, las migraciones deben correr
    /// como un paso del pipeline de despliegue, no en cada arranque.
    /// </summary>
    public static async Task InitializeDatabaseAsync(
        this IServiceProvider services,
        bool applyMigrations,
        bool seedDemoData,
        CancellationToken cancellationToken = default)
    {
        if (!applyMigrations && !seedDemoData) return;

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var logger = scope.ServiceProvider
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("OrderFlow.DatabaseInitializer");

        try
        {
            if (applyMigrations)
            {
                await db.Database.MigrateAsync(cancellationToken);
                logger.LogInformation("Base de datos al día: migraciones aplicadas.");
            }

            if (seedDemoData)
            {
                var clock = scope.ServiceProvider.GetRequiredService<TimeProvider>();
                var seeded = await DemoDataSeeder.SeedAsync(db, clock, cancellationToken);

                if (seeded)
                    logger.LogInformation(
                        "Datos demo cargados: tenants 'acme' y 'globex' (usuarios demo en el README).");
                else
                    logger.LogInformation("La base ya tiene tenants: se omite la carga de datos demo.");
            }
        }
        catch (NpgsqlException ex)
        {
            // Error de conexión o de credenciales: explicar la causa típica antes de caer
            logger.LogCritical(ex,
                "No se pudo inicializar PostgreSQL en {DataSource}: {Message}. Verifica que el contenedor " +
                "esté corriendo (docker compose -f docker-compose.dev.yml up -d) y que la cadena de " +
                "conexión use el puerto 5434 y las credenciales del compose.",
                db.Database.GetDbConnection().DataSource, ex.Message);
            throw;
        }

        if (applyMigrations)
            await MigrateReportingAsync(scope.ServiceProvider, logger, cancellationToken);
    }

    // La base de reporting solo necesita su esquema: el sync la llena desde PostgreSQL
    private static async Task MigrateReportingAsync(
        IServiceProvider services, ILogger logger, CancellationToken cancellationToken)
    {
        var reporting = services.GetRequiredService<ReportingDbContext>();
        try
        {
            await reporting.Database.MigrateAsync(cancellationToken);
            logger.LogInformation("Base de reporting al día: migraciones aplicadas.");
        }
        catch (SqlException ex)
        {
            logger.LogCritical(ex,
                "No se pudo inicializar SQL Server en {DataSource}: {Message}. Verifica que el contenedor " +
                "esté sano (docker compose -f docker-compose.dev.yml up -d --wait) y que la cadena " +
                "'Reporting' use el puerto 1435 y la contraseña del compose.",
                reporting.Database.GetDbConnection().DataSource, ex.Message);
            throw;
        }
    }
}
