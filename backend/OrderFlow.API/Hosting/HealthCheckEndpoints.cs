using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using OrderFlow.Infrastructure;

namespace OrderFlow.API.Hosting;

/// <summary>
/// /health/live: el proceso responde, sin consultar dependencias (un reinicio no arregla una
/// base caída). /health/ready: PostgreSQL y SQL Server; lo usa el balanceador.
/// Degraded responde 200: sin la base de reporting solo falla la analítica.
/// </summary>
public static class HealthCheckEndpoints
{
    public static IEndpointRouteBuilder MapOrderFlowHealthChecks(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = _ => false,
            ResponseWriter = WriteJsonAsync
        }).AllowAnonymous();

        endpoints.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains(HealthTags.Ready),
            ResponseWriter = WriteJsonAsync
        }).AllowAnonymous();

        return endpoints;
    }

    // Solo estados y duraciones: los mensajes de excepción no salen (pueden revelar hosts o usuarios)
    private static Task WriteJsonAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json; charset=utf-8";
        context.Response.Headers.CacheControl = "no-store";

        return JsonSerializer.SerializeAsync(context.Response.Body, new
        {
            status = report.Status.ToString(),
            durationMs = Math.Round(report.TotalDuration.TotalMilliseconds, 1),
            checks = report.Entries.ToDictionary(
                entry => entry.Key,
                entry => new
                {
                    status = entry.Value.Status.ToString(),
                    durationMs = Math.Round(entry.Value.Duration.TotalMilliseconds, 1)
                })
        }, cancellationToken: context.RequestAborted);
    }
}
