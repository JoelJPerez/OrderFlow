using System.Net;
using OrderFlow.Application.Features.Orders.Common;
using OrderFlow.IntegrationTests.Infrastructure;

namespace OrderFlow.IntegrationTests;

[Collection(ApiCollection.Name)]
public class OrderNumberingTests(OrderFlowApiFactory factory)
{
    [Fact]
    public async Task Each_tenant_has_its_own_sequence()
    {
        var acme = await factory.RegisterTenantAsync();
        var globex = await factory.RegisterTenantAsync();
        var acmeProduct = await acme.Admin.CreateProductAsync("SEQ-A", stock: 10);
        var globexProduct = await globex.Admin.CreateProductAsync("SEQ-B", stock: 10);

        var acmeFirst = await acme.Admin.CreateOrderOkAsync((acmeProduct.Id, 1));
        var acmeSecond = await acme.Admin.CreateOrderOkAsync((acmeProduct.Id, 1));
        var globexFirst = await globex.Admin.CreateOrderOkAsync((globexProduct.Id, 1));

        Assert.Equal("ORD-000001", acmeFirst.OrderNumber);
        Assert.Equal("ORD-000002", acmeSecond.OrderNumber);
        Assert.Equal("ORD-000001", globexFirst.OrderNumber);
    }

    [Fact]
    public async Task A_rejected_order_does_not_consume_a_number()
    {
        var tenant = await factory.RegisterTenantAsync();
        var product = await tenant.Admin.CreateProductAsync("SEQ-GAP", stock: 3);

        var first = await tenant.Admin.CreateOrderOkAsync((product.Id, 2));
        var rejected = await tenant.Admin.CreateOrderAsync((product.Id, 5));   // sin stock → 422
        var second = await tenant.Admin.CreateOrderOkAsync((product.Id, 1));

        // El rollback de la transacción también revierte el incremento del contador
        Assert.Equal(HttpStatusCode.UnprocessableEntity, rejected.StatusCode);
        Assert.Equal("ORD-000001", first.OrderNumber);
        Assert.Equal("ORD-000002", second.OrderNumber);
    }

    [Fact]
    public async Task Concurrent_orders_get_contiguous_numbers_even_when_some_fail()
    {
        var tenant = await factory.RegisterTenantAsync();
        var product = await tenant.Admin.CreateProductAsync("SEQ-RACE", stock: 8);

        // 20 pedidos simultáneos: 8 entran y 12 fallan por stock, intercalados al azar
        var responses = await Task.WhenAll(Enumerable.Range(0, 20)
            .Select(_ => tenant.Admin.CreateOrderAsync((product.Id, 1))));

        var created = responses.Where(r => r.StatusCode == HttpStatusCode.Created).ToList();
        var orders = await Task.WhenAll(created.Select(r => r.ReadAsync<OrderDto>(HttpStatusCode.Created)));
        var numbers = orders.Select(o => o.OrderNumber).Order().ToList();

        Assert.Equal(Enumerable.Range(1, 8).Select(n => $"ORD-{n:D6}"), numbers);
    }
}
