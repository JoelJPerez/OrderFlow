using System.Net.Http.Json;
using OrderFlow.Application.Features.Dashboard.GetDashboard;
using OrderFlow.Domain.Entities;
using OrderFlow.IntegrationTests.Infrastructure;

namespace OrderFlow.IntegrationTests;

[Collection(ApiCollection.Name)]
public class DashboardTests(OrderFlowApiFactory factory)
{
    [Fact]
    public async Task Kpis_count_confirmed_shipped_and_delivered_orders_as_sales()
    {
        var tenant = await factory.RegisterTenantAsync();
        var admin = tenant.Admin;
        var monitor = await admin.CreateProductAsync("DASH-MON", stock: 6, unitPrice: 100m, reorderPoint: 3);
        var cable = await admin.CreateProductAsync("DASH-CABLE", stock: 50, unitPrice: 5m, reorderPoint: 5);

        var confirmed = await admin.CreateOrderOkAsync((monitor.Id, 2));                   // 200: venta
        await admin.TransitionAsync(confirmed.Id, "confirm");

        var delivered = await admin.CreateOrderOkAsync((monitor.Id, 3), (cable.Id, 4));   // 320: venta
        await admin.TransitionAsync(delivered.Id, "confirm");
        await admin.TransitionAsync(delivered.Id, "ship");
        await admin.TransitionAsync(delivered.Id, "deliver");

        await admin.CreateOrderOkAsync((cable.Id, 1));                                    // 5: borrador, no es venta

        var cancelled = await admin.CreateOrderOkAsync((cable.Id, 10));                  // 50: cancelado, no es venta
        await admin.PostAsJsonAsync($"/api/orders/{cancelled.Id}/cancel", new { reason = "Prueba" }, TestApi.Json);

        var dashboard = await admin.GetJsonAsync<DashboardDto>("/api/dashboard");

        Assert.Equal(520m, dashboard.CurrentMonth.Amount);
        Assert.Equal(2, dashboard.CurrentMonth.OrderCount);
        Assert.Equal(260m, dashboard.CurrentMonth.AverageOrderValue);
        Assert.Equal(0, dashboard.PreviousMonth.OrderCount);

        var byStatus = dashboard.OrdersByStatus.ToDictionary(s => s.Status, s => (s.OrderCount, s.TotalAmount));
        Assert.Equal((1, 5m), byStatus[OrderStatus.Draft]);
        Assert.Equal((1, 200m), byStatus[OrderStatus.Confirmed]);
        Assert.Equal((0, 0m), byStatus[OrderStatus.Shipped]);
        Assert.Equal((1, 320m), byStatus[OrderStatus.Delivered]);
        Assert.Equal((1, 50m), byStatus[OrderStatus.Cancelled]);

        // Serie completa de 30 días que termina hoy (UTC), con los días sin ventas en cero
        Assert.Equal(GetDashboardQueryHandler.DailySalesDays, dashboard.DailySales.Count);
        Assert.Equal(DateOnly.FromDateTime(DateTime.UtcNow), dashboard.DailySales.Last().Day);
        Assert.Equal(520m, dashboard.DailySales.Last().Amount);
        Assert.Equal(520m, dashboard.DailySales.Sum(d => d.Amount));

        // Monitor: 6 - 3 despachados = 3 en bodega, 2 reservados → 1 disponible ≤ punto de reorden 3
        var lowStock = Assert.Single(dashboard.LowStockProducts);
        Assert.Equal(1, dashboard.LowStockCount);
        Assert.Equal(("DASH-MON", 3, 2, 1, 3),
            (lowStock.Sku, lowStock.QuantityOnHand, lowStock.QuantityReserved, lowStock.QuantityAvailable, lowStock.ReorderPoint));
    }

    [Fact]
    public async Task Inactive_products_never_show_as_low_stock()
    {
        var tenant = await factory.RegisterTenantAsync();
        var product = await tenant.Admin.CreateProductAsync("DASH-OLD", stock: 0, reorderPoint: 10);

        await tenant.Admin.PutAsJsonAsync($"/api/products/{product.Id}",
            new { name = "Descontinuado", unitPrice = 1m, isActive = false, reorderPoint = 10 }, TestApi.Json);

        var dashboard = await tenant.Admin.GetJsonAsync<DashboardDto>("/api/dashboard");

        Assert.Equal(0, dashboard.LowStockCount);
        Assert.Empty(dashboard.LowStockProducts);
    }
}
