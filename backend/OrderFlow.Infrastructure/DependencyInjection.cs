using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using OrderFlow.Application.Common.Interfaces;
using OrderFlow.Infrastructure.Persistence;
using OrderFlow.Infrastructure.Reporting;
using OrderFlow.Infrastructure.Reporting.Sync;
using OrderFlow.Infrastructure.Services;

namespace OrderFlow.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ITenantProvider, TenantProvider>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));     
        services.AddScoped<ICurrentUserService, CurrentUserService>();

        // Reporting: SQL Server con el tenant en SESSION_CONTEXT para Row-Level Security
        services.AddSingleton<TenantSessionContextInterceptor>();
        services.AddDbContext<ReportingDbContext>((sp, options) => options
            .UseSqlServer(configuration.GetConnectionString("Reporting"), sql => sql
                .MigrationsHistoryTable("__EFMigrationsHistory", ReportingDbContext.Schema))
            .AddInterceptors(sp.GetRequiredService<TenantSessionContextInterceptor>()));
        services.AddScoped<IReportingDbContext>(sp => sp.GetRequiredService<ReportingDbContext>());

        // Sync incremental PostgreSQL → SQL Server, alojado en la propia API
        services.Configure<ReportingSyncOptions>(configuration.GetSection(ReportingSyncOptions.Section));
        services.AddSingleton<ReportingSynchronizer>();
        services.AddHostedService<ReportingSyncWorker>();

        // Readiness: PostgreSQL es imprescindible (Unhealthy). Si SQL Server cae solo falla la
        // analítica, así que el estado es Degraded (HTTP 200) y la API sigue recibiendo tráfico.
        services.AddHealthChecks()
            .AddDbContextCheck<AppDbContext>("postgresql", tags: [HealthTags.Ready])
            .AddDbContextCheck<ReportingDbContext>("sqlserver",
                failureStatus: HealthStatus.Degraded, tags: [HealthTags.Ready]);

        return services;
    }
}