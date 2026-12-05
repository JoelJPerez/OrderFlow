using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.HttpOverrides;

namespace OrderFlow.API.Hosting;

/// <summary>
/// Configuración que depende de dónde corre la API: detrás de un proxy (nginx, ALB, CloudFront)
/// y con el frontend en el mismo origen o en otro.
/// Todo se lee de la configuración ya construida (app.Configuration), no de builder.Configuration,
/// para que las fuentes que se agregan al construir el host (tests, variables) también cuenten.
/// </summary>
public static class ProxyAndCorsExtensions
{
    public const string FrontendCorsPolicy = "Frontend";

    public static IServiceCollection AddOrderFlowProxyAndCors(this IServiceCollection services)
    {
        // X-Forwarded-For y X-Forwarded-Proto: la IP real del cliente llega a los logs y
        // Request.Scheme refleja el esquema público. Las redes conocidas se vacían porque el
        // proxy vive en una red privada (Docker o la VPC) cuyas IPs cambian; la API nunca se
        // publica directamente. ForwardLimit = proxies en la cadena (CloudFront + ALB = 2).
        services.AddOptions<ForwardedHeadersOptions>().Configure<IConfiguration>((options, configuration) =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = configuration.GetValue("ForwardedHeaders:ForwardLimit", 1);
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });

        // El token viaja en el header Authorization: no hacen falta credenciales (cookies)
        services.AddCors();
        services.AddOptions<CorsOptions>().Configure<IConfiguration>((options, configuration) =>
            options.AddPolicy(FrontendCorsPolicy, policy => policy
                .WithOrigins(AllowedOrigins(configuration))
                .AllowAnyHeader()
                .AllowAnyMethod()
                .SetPreflightMaxAge(TimeSpan.FromMinutes(10))));

        return services;
    }

    /// <summary>Con "ForwardedHeaders:Enabled"; va primero en el pipeline.</summary>
    public static WebApplication UseOrderFlowForwardedHeaders(this WebApplication app)
    {
        if (app.Configuration.GetValue<bool>("ForwardedHeaders:Enabled"))
            app.UseForwardedHeaders();
        return app;
    }

    /// <summary>
    /// CORS por configuración en cualquier entorno. Sin orígenes en "Cors:AllowedOrigins" no se
    /// agrega el middleware y el navegador bloquea cualquier llamada de otro origen. En
    /// producción el SPA y la API comparten origen (nginx o CloudFront), así que la lista queda
    /// vacía; si el frontend se publicara en otro dominio, basta con agregarlo ahí.
    /// Va antes de la autenticación: el preflight (OPTIONS) no lleva token.
    /// </summary>
    public static WebApplication UseOrderFlowCors(this WebApplication app)
    {
        if (AllowedOrigins(app.Configuration).Length > 0)
            app.UseCors(FrontendCorsPolicy);
        return app;
    }

    private static string[] AllowedOrigins(IConfiguration configuration) =>
        configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()?
            .Where(origin => !string.IsNullOrWhiteSpace(origin))
            .ToArray() ?? [];
}
