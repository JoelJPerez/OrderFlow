using System.Net;
using System.Net.Http.Json;
using OrderFlow.Application.Features.Analytics.Common;
using OrderFlow.Application.Features.Analytics.GetFulfillment;
using OrderFlow.Application.Features.Analytics.GetInventoryTurnover;
using OrderFlow.Application.Features.Analytics.GetReportingStatus;
using OrderFlow.Application.Features.Analytics.GetSalesByPeriod;
using OrderFlow.Application.Features.Analytics.GetTopProducts;
using OrderFlow.Application.Features.Dashboard.GetDashboard;
using OrderFlow.Domain.Entities;
using OrderFlow.IntegrationTests.Infrastructure;

namespace OrderFlow.IntegrationTests;

[Collection(ApiCollection.Name)]
public class AnalyticsTests(OrderFlowApiFactory factory)
{
    private static readonly DateTime March3 = new(2025, 3, 3, 0, 0, 0, DateTimeKind.Utc);   // lunes

    [Fact]
    public async Task Sales_count_the_same_orders_as_the_dashboard()
    {
        var tenant = await factory.RegisterTenantAsync();
        var admin = tenant.Admin;
        var monitor = await admin.CreateProductAsync("AN-MON", stock: 10, unitPrice: 100m);
        var cable = await admin.CreateProductAsync("AN-CABLE", stock: 50, unitPrice: 5m);

        var confirmed = await admin.CreateOrderOkAsync((monitor.Id, 2));                    // 200: venta
        await admin.TransitionAsync(confirmed.Id, "confirm");
        var delivered = await admin.CreateOrderOkAsync((monitor.Id, 3), (cable.Id, 10));   // 350: venta
        await admin.TransitionAsync(delivered.Id, "confirm");
        await admin.TransitionAsync(delivered.Id, "ship");
        await admin.TransitionAsync(delivered.Id, "deliver");
        await admin.CreateOrderOkAsync((cable.Id, 1));                                     // borrador
        var cancelled = await admin.CreateOrderOkAsync((cable.Id, 4));                    // cancelado
        await admin.PostAsJsonAsync($"/api/orders/{cancelled.Id}/cancel", new { reason = "Prueba" }, TestApi.Json);
        await factory.SyncReportingAsync();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var sales = await admin.GetJsonAsync<SalesReportDto>($"/api/analytics/sales?from={today:yyyy-MM-dd}&to={today:yyyy-MM-dd}");
        var dashboard = await admin.GetJsonAsync<DashboardDto>("/api/dashboard");

        Assert.Equal((550m, 2, 15, 275m),
            (sales.Totals.Revenue, sales.Totals.Orders, sales.Totals.Units, sales.Totals.AverageTicket));
        Assert.Equal(dashboard.DailySales.Last().Amount, sales.Totals.Revenue);
        Assert.Equal(550m, Assert.Single(sales.Periods).Revenue);
        Assert.Equal((today.AddDays(-1), today.AddDays(-1), 0), (sales.PreviousFrom, sales.PreviousTo, sales.PreviousTotals.Orders));

        var byRevenue = await admin.GetJsonAsync<TopProductsReportDto>("/api/analytics/top-products");
        var byUnits = await admin.GetJsonAsync<TopProductsReportDto>("/api/analytics/top-products?sortBy=units&limit=1");

        Assert.Equal((550m, 15), (byRevenue.TotalRevenue, byRevenue.TotalUnits));
        Assert.Equal([("AN-MON", 5, 500m, 2, 90.91m), ("AN-CABLE", 10, 50m, 1, 9.09m)],
            byRevenue.Items.Select(p => (p.Sku, p.Units, p.Revenue, p.Orders, p.RevenueShare)));
        Assert.Equal("AN-CABLE", Assert.Single(byUnits.Items).Sku);
    }

    [Fact]
    public async Task Sales_series_include_every_period_of_the_range()
    {
        var tenant = await factory.RegisterTenantAsync();

        // Del sábado 1 al lunes 31 de marzo de 2025: 6 semanas que empiezan en lunes
        var weekly = await tenant.Admin.GetJsonAsync<SalesReportDto>(
            "/api/analytics/sales?from=2025-03-01&to=2025-03-31&granularity=week");
        var monthly = await tenant.Admin.GetJsonAsync<SalesReportDto>(
            "/api/analytics/sales?from=2025-01-15&to=2025-03-01&granularity=month");

        Assert.Equal(
            [new DateOnly(2025, 2, 24), new(2025, 3, 3), new(2025, 3, 10), new(2025, 3, 17), new(2025, 3, 24), new(2025, 3, 31)],
            weekly.Periods.Select(p => p.PeriodStart));
        Assert.All(weekly.Periods, p => Assert.Equal(0m, p.Revenue));
        Assert.Equal([new DateOnly(2025, 1, 1), new(2025, 2, 1), new(2025, 3, 1)], monthly.Periods.Select(p => p.PeriodStart));
        Assert.Equal((new DateOnly(2025, 1, 29), new DateOnly(2025, 2, 28)), (weekly.PreviousFrom, weekly.PreviousTo));
    }

    [Fact]
    public async Task Fulfillment_reports_stage_averages_percentiles_and_distribution()
    {
        var tenant = await factory.RegisterTenantAsync();
        var product = await tenant.Admin.CreateProductAsync("AN-FUL", stock: 10);

        // Etapas (horas): confirmar, despachar, entregar → lead time 24, 48 y 96 horas
        (double Confirm, double Ship, double Deliver)[] timelines = [(2, 10, 24), (4, 24, 48), (6, 30, 96)];
        foreach (var (confirm, ship, deliver) in timelines)
        {
            var order = await tenant.Admin.CreateOrderOkAsync((product.Id, 1));
            await tenant.Admin.TransitionAsync(order.Id, "confirm");
            await tenant.Admin.TransitionAsync(order.Id, "ship");
            await tenant.Admin.TransitionAsync(order.Id, "deliver");
            await factory.ExecutePostgresAsync($"""
                UPDATE "Orders"
                SET "CreatedAt" = {March3}, "ConfirmedAt" = {March3.AddHours(confirm)},
                    "ShippedAt" = {March3.AddHours(ship)}, "DeliveredAt" = {March3.AddHours(deliver)},
                    "ChangedAt" = now()
                WHERE "Id" = {order.Id}
                """);
        }
        await factory.SyncReportingAsync();

        var report = await tenant.Admin.GetJsonAsync<FulfillmentReportDto>(
            "/api/analytics/fulfillment?from=2025-03-01&to=2025-03-31&granularity=week");

        Assert.Equal(3, report.DeliveredOrders);
        Assert.Equal(new FulfillmentStagesDto(4, 17.33, 34.67, 56), report.Averages);
        Assert.Equal((48d, 86.4d), (report.P50LeadTimeHours!.Value, report.P90LeadTimeHours!.Value));
        Assert.Equal([0, 1, 1, 1, 0, 0], report.Distribution.Select(b => b.Orders));
        Assert.Equal(6, report.Periods.Count);
        Assert.Equal(3, report.Periods.Single(p => p.PeriodStart == new DateOnly(2025, 3, 3)).DeliveredOrders);
        Assert.Null(report.Periods[0].Averages.LeadTimeHours);
    }

    [Fact]
    public async Task Inventory_turnover_uses_the_exact_average_stock_from_the_ledger()
    {
        var tenant = await factory.RegisterTenantAsync();
        var admin = tenant.Admin;
        var bolts = await admin.CreateProductAsync("AN-BOLT", stock: 100);
        var nuts = await admin.CreateProductAsync("AN-NUT", stock: 10);
        await admin.PostAsJsonAsync($"/api/products/{bolts.Id}/stock-adjustments", new { quantityChange = -20 }, TestApi.Json);
        var order = await admin.CreateOrderOkAsync((bolts.Id, 30));
        await admin.TransitionAsync(order.Id, "confirm");
        await admin.TransitionAsync(order.Id, "ship");

        // Kardex de marzo de 2025: pernos 100 el día 1, −20 el 6 y −30 despachados el 8;
        // tuercas recién creadas el día 9
        await MoveLedgerAsync(bolts.Id, "Opening", new DateTime(2025, 3, 1, 9, 0, 0, DateTimeKind.Utc));
        await MoveLedgerAsync(bolts.Id, "Adjustment", new DateTime(2025, 3, 6, 9, 0, 0, DateTimeKind.Utc));
        await MoveLedgerAsync(bolts.Id, "Shipment", new DateTime(2025, 3, 8, 9, 0, 0, DateTimeKind.Utc));
        await MoveLedgerAsync(nuts.Id, "Opening", new DateTime(2025, 3, 9, 9, 0, 0, DateTimeKind.Utc));
        await factory.SyncReportingAsync();

        var tenDays = await admin.GetJsonAsync<InventoryTurnoverReportDto>(
            "/api/analytics/inventory-turnover?from=2025-03-01&to=2025-03-10");
        var lastFive = await admin.GetJsonAsync<InventoryTurnoverReportDto>(
            "/api/analytics/inventory-turnover?from=2025-03-06&to=2025-03-10");

        // Stock diario de los pernos: 100 ×5, 80 ×2, 50 ×3 → 810 / 10 = 81
        var boltsTen = tenDays.Items.Single(p => p.Sku == "AN-BOLT");
        Assert.Equal((30, 81d, 0.37, 50, 16.67), (boltsTen.UnitsShipped, boltsTen.AverageOnHand,
            boltsTen.Turnover, boltsTen.ClosingStock, boltsTen.DaysOfCover));

        // Las tuercas existen 2 de los 10 días: su promedio es 10, no 2
        var nutsTen = tenDays.Items.Single(p => p.Sku == "AN-NUT");
        Assert.Equal((0, 10d, 0d, 10, (double?)null),
            (nutsTen.UnitsShipped, nutsTen.AverageOnHand, nutsTen.Turnover, nutsTen.ClosingStock, nutsTen.DaysOfCover));

        // Desde el día 6 el saldo inicial es 100: 80 ×2, 50 ×3 → 310 / 5 = 62
        var boltsFive = lastFive.Items.Single(p => p.Sku == "AN-BOLT");
        Assert.Equal((30, 62d, 50), (boltsFive.UnitsShipped, boltsFive.AverageOnHand, boltsFive.ClosingStock));
        Assert.Equal((10, 30, 91d), (tenDays.Days, tenDays.UnitsShipped, tenDays.AverageOnHand));
    }

    [Fact]
    public async Task Status_reports_when_the_data_was_last_synced()
    {
        var tenant = await factory.RegisterTenantAsync();
        var before = DateTime.UtcNow;
        await factory.SyncReportingAsync();

        var status = await tenant.Admin.GetJsonAsync<ReportingStatusDto>("/api/analytics/status");

        Assert.Equal(3, status.Streams.Count);
        Assert.NotNull(status.DataAsOf);
        Assert.True(status.DataAsOf >= before.AddSeconds(-1), $"DataAsOf {status.DataAsOf:O} es anterior a {before:O}.");
    }

    [Theory]
    [InlineData("/api/analytics/sales?from=2025-03-10&to=2025-03-01", "To", "La fecha final debe ser igual o posterior a la inicial.")]
    [InlineData("/api/analytics/sales?from=2022-01-01&to=2025-01-01", "From", "El rango no puede superar los 2 años (731 días).")]
    [InlineData("/api/analytics/fulfillment?from=1999-12-01&to=2000-01-31", "From", "Las fechas deben estar entre los años 2000 y 2099.")]
    [InlineData("/api/analytics/top-products?limit=0", "Limit", null)]
    [InlineData("/api/analytics/top-products?limit=51", "Limit", null)]
    public async Task Invalid_ranges_and_limits_are_rejected_in_spanish(string url, string field, string? message)
    {
        var tenant = await factory.RegisterTenantAsync();

        var problem = await (await tenant.Admin.GetAsync(url)).ReadAsync<ProblemBody>(HttpStatusCode.BadRequest);

        var errors = Assert.Single(problem.Errors!).Value;
        Assert.Equal(field, Assert.Single(problem.Errors!).Key);
        if (message is not null)
            Assert.Equal(message, Assert.Single(errors));
        else
            Assert.Contains("entre 1 y 50", Assert.Single(errors));
    }

    [Fact]
    public async Task Viewers_can_read_analytics_and_anonymous_users_cannot()
    {
        var tenant = await factory.RegisterTenantAsync();
        var viewer = await factory.CreateUserClientAsync(tenant, UserRole.Viewer);
        var anonymous = factory.CreateClient();

        foreach (var url in new[]
                 {
                     "/api/analytics/sales", "/api/analytics/top-products", "/api/analytics/fulfillment",
                     "/api/analytics/inventory-turnover", "/api/analytics/status"
                 })
        {
            Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync(url)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(url)).StatusCode);
        }
    }

    private Task MoveLedgerAsync(Guid productId, string type, DateTime occurredAt) =>
        factory.ExecutePostgresAsync($"""
            UPDATE "InventoryMovements" AS m
            SET "OccurredAt" = {occurredAt}, "ChangedAt" = now()
            FROM "InventoryItems" AS i
            WHERE m."InventoryItemId" = i."Id" AND i."ProductId" = {productId} AND m."Type" = {type}
            """);
}
