using System.Net;
using System.Net.Http.Json;
using OrderFlow.Domain.Entities;
using OrderFlow.IntegrationTests.Infrastructure;

namespace OrderFlow.IntegrationTests;

/// <summary>
/// Las políticas por capacidad dependen de que el claim de rol del JWT se mapee bien al
/// validar el token: estos tests lo cubren de punta a punta.
/// </summary>
[Collection(ApiCollection.Name)]
public class AuthorizationTests(OrderFlowApiFactory factory)
{
    [Theory]
    [InlineData("/api/orders")]
    [InlineData("/api/products")]
    [InlineData("/api/dashboard")]
    [InlineData("/api/auth/me")]
    public async Task Anonymous_requests_are_rejected(string url)
    {
        var anonymous = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task A_viewer_can_read_but_not_write()
    {
        var tenant = await factory.RegisterTenantAsync();
        var product = await tenant.Admin.CreateProductAsync("AUTH-V", stock: 10);
        var viewer = await factory.CreateUserClientAsync(tenant, UserRole.Viewer);

        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync("/api/orders")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync("/api/products")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync("/api/dashboard")).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.CreateOrderAsync((product.Id, 1))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsJsonAsync(
            $"/api/products/{product.Id}/stock-adjustments", new { quantityChange = 5 }, TestApi.Json)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync("/api/users")).StatusCode);
    }

    [Fact]
    public async Task An_operator_manages_orders_and_stock_but_not_the_catalog_or_users()
    {
        var tenant = await factory.RegisterTenantAsync();
        var product = await tenant.Admin.CreateProductAsync("AUTH-O", stock: 10);
        var operatorClient = await factory.CreateUserClientAsync(tenant, UserRole.Operator);

        Assert.Equal(HttpStatusCode.Created, (await operatorClient.CreateOrderAsync((product.Id, 1))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await operatorClient.PostAsJsonAsync(
            $"/api/products/{product.Id}/stock-adjustments", new { quantityChange = 5 }, TestApi.Json)).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden, (await operatorClient.PostAsJsonAsync("/api/products",
            new { sku = "AUTH-O-2", name = "Otro", unitPrice = 1m, initialStock = 1, reorderPoint = 0 }, TestApi.Json)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await operatorClient.DeleteAsync($"/api/products/{product.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await operatorClient.GetAsync("/api/users")).StatusCode);
    }
}
