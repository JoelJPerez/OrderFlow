using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrderFlow.Infrastructure.Persistence.Seed;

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
}
