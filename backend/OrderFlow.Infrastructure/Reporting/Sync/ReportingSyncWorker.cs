using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace OrderFlow.Infrastructure.Reporting.Sync;

/// <summary>
/// Host del sync dentro de la API: una corrida al arrancar y luego una por intervalo. Un
/// error en un ciclo se registra y no tumba la API; el siguiente ciclo reintenta desde el
/// último watermark confirmado.
/// </summary>
public sealed class ReportingSyncWorker(
    ReportingSynchronizer synchronizer,
    IOptions<ReportingSyncOptions> options,
    ILogger<ReportingSyncWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            logger.LogInformation("Sync de reporting desactivado (Reporting:Sync:Enabled = false).");
            return;
        }

        using var timer = new PeriodicTimer(options.Value.Interval);
        do
        {
            try
            {
                await synchronizer.SyncAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Falló el sync de reporting; se reintenta en el próximo ciclo.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
