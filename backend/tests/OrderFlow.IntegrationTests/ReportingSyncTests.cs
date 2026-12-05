using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Domain.Entities;
using OrderFlow.Infrastructure.Reporting.Sync;
using OrderFlow.IntegrationTests.Infrastructure;

namespace OrderFlow.IntegrationTests;

[Collection(ApiCollection.Name)]
public class ReportingSyncTests(OrderFlowApiFactory factory)
{
    [Fact]
    public async Task The_first_sync_copies_everything_and_a_second_one_applies_nothing()
    {
        var tenant = await factory.RegisterTenantAsync();
        var tenantId = await tenant.GetTenantIdAsync();
        var drill = await tenant.Admin.CreateProductAsync("SYNC-DRILL", stock: 20, unitPrice: 50m);
        var order = await tenant.Admin.CreateOrderOkAsync((drill.Id, 3));
        await tenant.Admin.TransitionAsync(order.Id, "confirm");
        await tenant.Admin.TransitionAsync(order.Id, "ship");

        var first = await factory.SyncReportingAsync();

        Assert.False(first.Skipped);
        await using (var reporting = factory.ReportingFor(tenantId))
        {
            var product = await reporting.DimProducts.SingleAsync();
            var fact = await reporting.FactOrders.SingleAsync();
            var line = await reporting.FactOrderLines.SingleAsync();
            var movements = await reporting.FactInventoryMovements.OrderBy(m => m.OccurredAt).ToListAsync();

            Assert.Equal(("SYNC-DRILL", false), (product.Sku, product.IsDeleted));
            Assert.Equal((OrderStatus.Shipped, 150m, 3, 1), (fact.Status, fact.Total, fact.Units, fact.LineCount));
            Assert.NotNull(fact.HoursToShip);
            Assert.Equal((drill.Id, 3, 150m), (line.ProductId, line.Quantity, line.LineTotal));
            Assert.Equal([(InventoryMovementType.Opening, 20), (InventoryMovementType.Shipment, -3)],
                movements.Select(m => (m.Type, m.QuantityChange)));
        }

        // Releer el lookback no cambia nada: el MERGE solo aplica lo que cambió
        var second = await factory.SyncReportingAsync();
        Assert.False(second.Skipped);
        Assert.Equal(0, second.Total);
    }

    [Fact]
    public async Task Later_changes_reach_the_warehouse()
    {
        var tenant = await factory.RegisterTenantAsync();
        var tenantId = await tenant.GetTenantIdAsync();
        var tape = await tenant.Admin.CreateProductAsync("SYNC-TAPE", stock: 20, unitPrice: 4m);
        var toShip = await tenant.Admin.CreateOrderOkAsync((tape.Id, 5));
        await tenant.Admin.TransitionAsync(toShip.Id, "confirm");
        var toCancel = await tenant.Admin.CreateOrderOkAsync((tape.Id, 2));
        await factory.SyncReportingAsync();

        await tenant.Admin.TransitionAsync(toShip.Id, "ship");
        await tenant.Admin.PostAsJsonAsync($"/api/orders/{toCancel.Id}/cancel", new { reason = "Prueba" }, TestApi.Json);
        await tenant.Admin.PostAsJsonAsync($"/api/products/{tape.Id}/stock-adjustments", new { quantityChange = 7 }, TestApi.Json);
        await tenant.Admin.PutAsJsonAsync($"/api/products/{tape.Id}",
            new { name = "Cinta renombrada", unitPrice = 4.5m, isActive = true, reorderPoint = 0 }, TestApi.Json);

        var result = await factory.SyncReportingAsync();

        // 1 producto, 2 pedidos con su línea cada uno, 2 movimientos nuevos (despacho y ajuste)
        Assert.Equal(1, result.RowsApplied[ReportingSynchronizer.ProductsStream]);
        Assert.Equal(4, result.RowsApplied[ReportingSynchronizer.OrdersStream]);
        Assert.Equal(2, result.RowsApplied[ReportingSynchronizer.MovementsStream]);

        await using var reporting = factory.ReportingFor(tenantId);
        var orders = await reporting.FactOrders.ToDictionaryAsync(o => o.OrderId, o => o.Status);
        Assert.Equal(OrderStatus.Shipped, orders[toShip.Id]);
        Assert.Equal(OrderStatus.Cancelled, orders[toCancel.Id]);
        Assert.Equal(("Cinta renombrada", 4.5m), await reporting.DimProducts.Select(p => ValueTuple.Create(p.Name, p.UnitPrice)).SingleAsync());
        Assert.Equal(20 - 5 + 7, await reporting.FactInventoryMovements.SumAsync(m => m.QuantityChange));
    }

    [Fact]
    public async Task A_late_commit_inside_the_lookback_is_not_lost()
    {
        var tenant = await factory.RegisterTenantAsync();
        var tenantId = await tenant.GetTenantIdAsync();
        var vest = await tenant.Admin.CreateProductAsync("SYNC-VEST", stock: 5);
        await factory.SyncReportingAsync();

        // Una transacción que confirmó tarde: su marca quedó por detrás del watermark ya copiado
        await factory.ExecutePostgresAsync($"""
            UPDATE "Products"
            SET "Name" = 'Llegó tarde',
                "ChangedAt" = (SELECT max("ChangedAt") FROM "Products") - interval '1 minute'
            WHERE "Id" = {vest.Id}
            """);
        await factory.SyncReportingAsync();

        await using var reporting = factory.ReportingFor(tenantId);
        Assert.Equal("Llegó tarde", await reporting.DimProducts.Select(p => p.Name).SingleAsync());
    }

    [Fact]
    public async Task A_deleted_product_is_flagged_and_keeps_its_sales_history()
    {
        var tenant = await factory.RegisterTenantAsync();
        var tenantId = await tenant.GetTenantIdAsync();
        var lamp = await tenant.Admin.CreateProductAsync("SYNC-LAMP", stock: 0);
        var sold = await tenant.Admin.CreateProductAsync("SYNC-SOLD", stock: 10);
        var order = await tenant.Admin.CreateOrderOkAsync((sold.Id, 1));
        await tenant.Admin.TransitionAsync(order.Id, "confirm");
        await factory.SyncReportingAsync();

        await tenant.Admin.DeleteAsync($"/api/products/{lamp.Id}");
        await factory.SyncReportingAsync();

        await using var reporting = factory.ReportingFor(tenantId);
        var products = await reporting.DimProducts.ToDictionaryAsync(p => p.Sku, p => p.IsDeleted);
        Assert.True(products["SYNC-LAMP"]);
        Assert.False(products["SYNC-SOLD"]);
        Assert.Single(await reporting.FactOrderLines.ToListAsync());
    }

    [Fact]
    public async Task Concurrent_runs_never_duplicate_rows()
    {
        var tenant = await factory.RegisterTenantAsync();
        var tenantId = await tenant.GetTenantIdAsync();
        await factory.SyncReportingAsync();   // deja al día lo que hayan dejado otros tests

        var glove = await tenant.Admin.CreateProductAsync("SYNC-GLOVE", stock: 30);
        await tenant.Admin.CreateOrderOkAsync((glove.Id, 2));

        var runs = await Task.WhenAll(factory.SyncReportingAsync(), factory.SyncReportingAsync());

        // El applock deja pasar a una; la otra se salta el ciclo o llega después y no aplica nada.
        // Entre las dos: 1 producto + 1 pedido + 1 línea + 1 saldo inicial, cada uno una sola vez
        Assert.Contains(runs, r => !r.Skipped);
        Assert.Equal(4, runs.Sum(r => r.Total));

        await using var reporting = factory.ReportingFor(tenantId);
        Assert.Equal(1, await reporting.FactOrders.CountAsync());
        Assert.Equal(1, await reporting.FactOrderLines.CountAsync());
        Assert.Equal(1, await reporting.FactInventoryMovements.CountAsync());
    }
}
