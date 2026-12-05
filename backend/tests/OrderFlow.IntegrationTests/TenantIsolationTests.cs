using System.Net;
using System.Net.Http.Json;
using OrderFlow.Application.Common.Models;
using OrderFlow.Application.Features.Analytics.GetFulfillment;
using OrderFlow.Application.Features.Analytics.GetInventoryTurnover;
using OrderFlow.Application.Features.Analytics.GetSalesByPeriod;
using OrderFlow.Application.Features.Analytics.GetTopProducts;
using OrderFlow.Application.Features.Dashboard.GetDashboard;
using OrderFlow.Application.Features.Orders.Common;
using OrderFlow.Application.Features.Products.Common;
using OrderFlow.Application.Features.Users.Common;
using OrderFlow.Domain.Entities;
using OrderFlow.IntegrationTests.Infrastructure;

namespace OrderFlow.IntegrationTests;

[Collection(ApiCollection.Name)]
public class TenantIsolationTests(OrderFlowApiFactory factory)
{
    [Fact]
    public async Task A_tenant_never_sees_another_tenants_data()
    {
        var acme = await factory.RegisterTenantAsync();
        var globex = await factory.RegisterTenantAsync();
        var product = await acme.Admin.CreateProductAsync("ISO-1", stock: 10);
        var order = await acme.Admin.CreateOrderOkAsync((product.Id, 2));

        var products = await globex.Admin.GetJsonAsync<PagedResult<ProductDto>>("/api/products?includeInactive=true");
        var orders = await globex.Admin.GetJsonAsync<PagedResult<OrderSummaryDto>>("/api/orders");
        var users = await globex.Admin.GetJsonAsync<List<UserDto>>("/api/users");

        Assert.Empty(products.Items);
        Assert.Empty(orders.Items);
        Assert.Equal(globex.AdminEmail, Assert.Single(users).Email);

        // Por id, un recurso de otro tenant "no existe": 404, nunca 403 (no se confirma que el id es válido)
        Assert.Equal(HttpStatusCode.NotFound, (await globex.Admin.GetAsync($"/api/products/{product.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await globex.Admin.GetAsync($"/api/orders/{order.Id}")).StatusCode);
    }

    [Fact]
    public async Task A_tenant_cannot_act_on_another_tenants_resources()
    {
        var acme = await factory.RegisterTenantAsync();
        var globex = await factory.RegisterTenantAsync();
        var product = await acme.Admin.CreateProductAsync("ISO-2", stock: 10);
        var order = await acme.Admin.CreateOrderOkAsync((product.Id, 3));

        HttpResponseMessage[] attempts =
        [
            await globex.Admin.CreateOrderAsync((product.Id, 1)),
            await globex.Admin.PostAsJsonAsync($"/api/orders/{order.Id}/confirm", new { }, TestApi.Json),
            await globex.Admin.PostAsJsonAsync($"/api/orders/{order.Id}/cancel", new { reason = "Intento ajeno" }, TestApi.Json),
            await globex.Admin.PostAsJsonAsync($"/api/products/{product.Id}/stock-adjustments", new { quantityChange = -5 }, TestApi.Json),
            await globex.Admin.PutAsJsonAsync($"/api/products/{product.Id}",
                new { name = "Cambiado", unitPrice = 1m, isActive = false, reorderPoint = 0 }, TestApi.Json),
            await globex.Admin.DeleteAsync($"/api/products/{product.Id}")
        ];

        Assert.All(attempts, response => Assert.Equal(HttpStatusCode.NotFound, response.StatusCode));

        // Del lado del dueño no cambió nada
        var productAfter = await acme.Admin.GetJsonAsync<ProductDto>($"/api/products/{product.Id}");
        var orderAfter = await acme.Admin.GetJsonAsync<OrderDto>($"/api/orders/{order.Id}");
        Assert.Equal(("Producto ISO-2", true, 10, 3),
            (productAfter.Name, productAfter.IsActive, productAfter.QuantityOnHand, productAfter.QuantityReserved));
        Assert.Equal(OrderStatus.Draft, orderAfter.Status);
    }

    [Fact]
    public async Task Two_tenants_can_use_the_same_sku()
    {
        var acme = await factory.RegisterTenantAsync();
        var globex = await factory.RegisterTenantAsync();

        var first = await acme.Admin.CreateProductAsync("SHARED-SKU", stock: 1);
        var second = await globex.Admin.CreateProductAsync("SHARED-SKU", stock: 1);

        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public async Task The_dashboard_read_model_only_counts_the_callers_tenant()
    {
        var acme = await factory.RegisterTenantAsync();
        var globex = await factory.RegisterTenantAsync();
        var product = await acme.Admin.CreateProductAsync("ISO-DASH", stock: 10, reorderPoint: 20);
        var order = await acme.Admin.CreateOrderOkAsync((product.Id, 2));
        await acme.Admin.TransitionAsync(order.Id, "confirm");

        var acmeDashboard = await acme.Admin.GetJsonAsync<DashboardDto>("/api/dashboard");
        var globexDashboard = await globex.Admin.GetJsonAsync<DashboardDto>("/api/dashboard");

        Assert.Equal(1, acmeDashboard.CurrentMonth.OrderCount);
        Assert.Equal(1, acmeDashboard.LowStockCount);

        // La vista OrderDailyStats hereda el filtro de tenant de AppDbContext
        Assert.All(globexDashboard.OrdersByStatus, s => Assert.Equal(0, s.OrderCount));
        Assert.Equal(0, globexDashboard.CurrentMonth.OrderCount);
        Assert.Equal(0, globexDashboard.LowStockCount);
        Assert.Empty(globexDashboard.LowStockProducts);
    }

    [Fact]
    public async Task Analytics_only_see_the_callers_tenant()
    {
        var acme = await factory.RegisterTenantAsync();
        var globex = await factory.RegisterTenantAsync();
        await SellAndDeliverAsync(acme, "ISO-AN-A", quantity: 2, unitPrice: 30m);
        await SellAndDeliverAsync(globex, "ISO-AN-G", quantity: 5, unitPrice: 7m);
        await factory.SyncReportingAsync();

        foreach (var (tenant, sku, revenue) in new[] { (acme, "ISO-AN-A", 60m), (globex, "ISO-AN-G", 35m) })
        {
            var sales = await tenant.Admin.GetJsonAsync<SalesReportDto>("/api/analytics/sales");
            var top = await tenant.Admin.GetJsonAsync<TopProductsReportDto>("/api/analytics/top-products");
            var fulfillment = await tenant.Admin.GetJsonAsync<FulfillmentReportDto>("/api/analytics/fulfillment");
            var turnover = await tenant.Admin.GetJsonAsync<InventoryTurnoverReportDto>("/api/analytics/inventory-turnover");

            Assert.Equal((revenue, 1), (sales.Totals.Revenue, sales.Totals.Orders));
            Assert.Equal(sku, Assert.Single(top.Items).Sku);
            Assert.Equal(1, fulfillment.DeliveredOrders);
            Assert.Equal(sku, Assert.Single(turnover.Items).Sku);
        }
    }

    [Fact]
    public async Task Row_level_security_filters_hand_written_sql_in_the_reporting_database()
    {
        var acme = await factory.RegisterTenantAsync();
        var globex = await factory.RegisterTenantAsync();
        var acmeId = await acme.GetTenantIdAsync();
        var globexId = await globex.GetTenantIdAsync();
        await SellAndDeliverAsync(acme, "ISO-RLS-A", quantity: 1, unitPrice: 10m);
        await SellAndDeliverAsync(globex, "ISO-RLS-G", quantity: 1, unitPrice: 10m);
        await factory.SyncReportingAsync();

        // Ni el filtro de EF ni un WHERE: solo la política de la base decide qué filas se ven
        const string globexOrders = "SELECT COUNT(*) FROM rpt.FactOrder WHERE TenantId = @globex";
        Assert.Equal(0, await factory.ReportingCountAsync(globexOrders, acmeId, ("@globex", globexId)));
        Assert.Equal(1, await factory.ReportingCountAsync(globexOrders, globexId, ("@globex", globexId)));

        // Sin tenant en la sesión, ninguna tabla con tenant devuelve filas
        foreach (var table in new[] { "DimProduct", "FactOrder", "FactOrderLine", "FactInventoryMovement" })
            Assert.Equal(0, await factory.ReportingCountAsync($"SELECT COUNT(*) FROM rpt.{table}"));

        // El contexto es de solo lectura: una sesión no puede cambiarse de tenant
        await Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(() => factory.ReportingCountAsync(
            "EXEC sys.sp_set_session_context @key = N'TenantId', @value = @globex; SELECT 0;", acmeId, ("@globex", globexId)));
    }

    private static async Task SellAndDeliverAsync(TestTenant tenant, string sku, int quantity, decimal unitPrice)
    {
        var product = await tenant.Admin.CreateProductAsync(sku, stock: 10, unitPrice: unitPrice);
        var order = await tenant.Admin.CreateOrderOkAsync((product.Id, quantity));
        foreach (var action in new[] { "confirm", "ship", "deliver" })
            await tenant.Admin.TransitionAsync(order.Id, action);
    }
}
