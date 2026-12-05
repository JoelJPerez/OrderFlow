using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using OrderFlow.IntegrationTests.Infrastructure;

namespace OrderFlow.IntegrationTests;

/// <summary>Lo que necesita un balanceador o un proxy: health checks y CORS por configuración.</summary>
[Collection(ApiCollection.Name)]
public class HostingTests(OrderFlowApiFactory factory)
{
    public const string AllowedOrigin = "https://app.orderflow.test";

    private sealed record HealthBody(string Status, Dictionary<string, HealthEntry> Checks);
    private sealed record HealthEntry(string Status);

    [Fact]
    public async Task Liveness_does_not_check_dependencies()
    {
        var response = await factory.CreateClient().GetAsync("/health/live");

        var body = await response.ReadAsync<HealthBody>(HttpStatusCode.OK);
        Assert.Equal("Healthy", body.Status);
        Assert.Empty(body.Checks);
    }

    [Fact]
    public async Task Readiness_checks_both_databases_without_authentication()
    {
        var response = await factory.CreateClient().GetAsync("/health/ready");

        var body = await response.ReadAsync<HealthBody>(HttpStatusCode.OK);
        Assert.Equal("Healthy", body.Status);
        Assert.Equal("Healthy", body.Checks["postgresql"].Status);
        Assert.Equal("Healthy", body.Checks["sqlserver"].Status);
    }

    [Fact]
    public async Task Readiness_is_degraded_but_200_when_the_reporting_database_is_down()
    {
        // Otra API sobre el mismo PostgreSQL, con la base de reporting inalcanzable
        await using var withoutReporting = factory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Reporting"] =
                    "Server=127.0.0.1,1;Database=orderflow_reporting;User Id=sa;Password=x;Connect Timeout=2;TrustServerCertificate=True",
                ["Database:MigrateOnStartup"] = "false"
            })));

        var response = await withoutReporting.CreateClient().GetAsync("/health/ready");

        var body = await response.ReadAsync<HealthBody>(HttpStatusCode.OK);
        Assert.Equal("Degraded", body.Status);
        Assert.Equal("Healthy", body.Checks["postgresql"].Status);
        Assert.Equal("Degraded", body.Checks["sqlserver"].Status);
    }

    [Fact]
    public async Task Cors_preflight_is_allowed_only_for_configured_origins()
    {
        var client = factory.CreateClient();

        var allowed = await client.SendAsync(Preflight(AllowedOrigin));
        Assert.Equal(AllowedOrigin, allowed.Headers.GetValues("Access-Control-Allow-Origin").Single());

        var rejected = await client.SendAsync(Preflight("https://evil.example"));
        Assert.False(rejected.Headers.Contains("Access-Control-Allow-Origin"));
    }

    private static HttpRequestMessage Preflight(string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/products");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");
        return request;
    }
}
