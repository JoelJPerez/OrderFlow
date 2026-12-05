using System.Net;
using System.Net.Http.Json;
using OrderFlow.IntegrationTests.Infrastructure;

namespace OrderFlow.IntegrationTests;

/// <summary>Contrato de errores RFC 7807 del que depende el frontend.</summary>
[Collection(ApiCollection.Name)]
public class ProblemDetailsTests(OrderFlowApiFactory factory)
{
    [Fact]
    public async Task Validation_errors_are_grouped_by_field_and_in_Spanish()
    {
        var tenant = await factory.RegisterTenantAsync();

        var response = await tenant.Admin.PostAsJsonAsync("/api/orders", new
        {
            customerName = "",
            lines = new[] { new { productId = Guid.NewGuid(), quantity = 0 } }
        }, TestApi.Json);

        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.ReadAsync<ProblemBody>(HttpStatusCode.BadRequest);

        Assert.Equal("Se produjeron uno o más errores de validación.", problem.Title);
        Assert.NotNull(problem.Errors);
        // El servidor de pruebas corre en inglés: el mensaje igual debe llegar en español
        Assert.Contains("vacío", Assert.Single(problem.Errors["CustomerName"]));
        Assert.True(problem.Errors.ContainsKey("Lines[0].Quantity"));
    }

    [Fact]
    public async Task Business_rule_violations_are_422_with_the_domain_message()
    {
        var tenant = await factory.RegisterTenantAsync();
        var product = await tenant.Admin.CreateProductAsync("PD-STOCK", stock: 2);

        var problem = await (await tenant.Admin.CreateOrderAsync((product.Id, 3)))
            .ReadAsync<ProblemBody>(HttpStatusCode.UnprocessableEntity);

        Assert.Equal("Stock insuficiente para 'PD-STOCK': solicitado 3, disponible 2.", problem.Title);
        Assert.Null(problem.Errors);
    }

    [Fact]
    public async Task Duplicates_are_409()
    {
        var tenant = await factory.RegisterTenantAsync();
        await tenant.Admin.CreateProductAsync("PD-DUP", stock: 1);

        var problem = await (await tenant.Admin.PostAsJsonAsync("/api/products",
                new { sku = "PD-DUP", name = "Repetido", unitPrice = 1m, initialStock = 1, reorderPoint = 0 }, TestApi.Json))
            .ReadAsync<ProblemBody>(HttpStatusCode.Conflict);

        Assert.Equal("Ya existe un producto con SKU 'PD-DUP'.", problem.Title);
    }

    [Fact]
    public async Task Unknown_resources_are_404()
    {
        var tenant = await factory.RegisterTenantAsync();

        var problem = await (await tenant.Admin.GetAsync($"/api/orders/{Guid.Empty}"))
            .ReadAsync<ProblemBody>(HttpStatusCode.NotFound);

        Assert.StartsWith("Pedido con id", problem.Title);
    }
}
