using System.Net;
using OrderFlow.Application.Features.Products.Common;
using OrderFlow.IntegrationTests.Infrastructure;

namespace OrderFlow.IntegrationTests;

[Collection(ApiCollection.Name)]
public class OversellTests(OrderFlowApiFactory factory)
{
    [Fact]
    public async Task Concurrent_orders_never_reserve_more_than_the_stock()
    {
        var tenant = await factory.RegisterTenantAsync();
        var product = await tenant.Admin.CreateProductAsync("HOT-1", stock: 5);

        // 20 pedidos simultáneos de 1 unidad compiten por 5 unidades
        var responses = await Task.WhenAll(Enumerable.Range(0, 20)
            .Select(_ => tenant.Admin.CreateOrderAsync((product.Id, 1))));

        Assert.Equal(5, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(15, responses.Count(r => r.StatusCode == HttpStatusCode.UnprocessableEntity));

        var after = await tenant.Admin.GetJsonAsync<ProductDto>($"/api/products/{product.Id}");
        Assert.Equal(5, after.QuantityOnHand);
        Assert.Equal(5, after.QuantityReserved);
        Assert.Equal(0, after.QuantityAvailable);
    }

    [Fact]
    public async Task A_rejected_multi_line_order_reserves_nothing()
    {
        var tenant = await factory.RegisterTenantAsync();
        var bolts = await tenant.Admin.CreateProductAsync("MIX-BOLT", stock: 10);
        var nuts = await tenant.Admin.CreateProductAsync("MIX-NUT", stock: 10);

        // Cada pedido lleva 1 perno y 2 tuercas: las tuercas alcanzan para 5 pedidos. En los
        // rechazados la línea de pernos ya se había reservado en memoria; el rollback la descarta.
        var responses = await Task.WhenAll(Enumerable.Range(0, 12)
            .Select(_ => tenant.Admin.CreateOrderAsync((bolts.Id, 1), (nuts.Id, 2))));

        Assert.Equal(5, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(7, responses.Count(r => r.StatusCode == HttpStatusCode.UnprocessableEntity));

        var boltsAfter = await tenant.Admin.GetJsonAsync<ProductDto>($"/api/products/{bolts.Id}");
        var nutsAfter = await tenant.Admin.GetJsonAsync<ProductDto>($"/api/products/{nuts.Id}");
        Assert.Equal(5, boltsAfter.QuantityReserved);
        Assert.Equal(10, nutsAfter.QuantityReserved);
        Assert.Equal(0, nutsAfter.QuantityAvailable);
    }
}
