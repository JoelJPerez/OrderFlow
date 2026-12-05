using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using OrderFlow.Application.Features.Auth.Login;
using OrderFlow.Application.Features.Auth.RegisterTenant;
using OrderFlow.Application.Features.Orders.Common;
using OrderFlow.Application.Features.Products.Common;
using OrderFlow.Domain.Entities;

namespace OrderFlow.IntegrationTests.Infrastructure;

/// <summary>Un tenant recién registrado y un cliente HTTP autenticado como su Admin.</summary>
public sealed record TestTenant(string Slug, string AdminEmail, HttpClient Admin);

/// <summary>Cuerpo RFC 7807 que devuelve el middleware de errores.</summary>
public sealed record ProblemBody(string Title, int Status, Dictionary<string, string[]>? Errors);

/// <summary>Atajos sobre la API HTTP: los tests hablan con ella como lo haría el frontend.</summary>
public static class TestApi
{
    public const string Password = "Password123!";

    // Mismo contrato JSON que la API: camelCase y enums como texto
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task<TestTenant> RegisterTenantAsync(this OrderFlowApiFactory factory)
    {
        var slug = $"t-{Guid.NewGuid():N}";
        var email = $"admin@{slug}.test";
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register-tenant", new
        {
            companyName = $"Empresa {slug}",
            slug,
            adminEmail = email,
            adminFullName = "Admin de prueba",
            password = Password
        }, Json);

        var result = await response.ReadAsync<RegisterTenantResult>(HttpStatusCode.OK);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", result.Token);

        return new TestTenant(slug, email, client);
    }

    /// <summary>Crea un usuario con ese rol en el tenant y devuelve un cliente autenticado como él.</summary>
    public static async Task<HttpClient> CreateUserClientAsync(
        this OrderFlowApiFactory factory, TestTenant tenant, UserRole role)
    {
        var email = $"{role.ToString().ToLowerInvariant()}-{Guid.NewGuid():N}@{tenant.Slug}.test";
        var created = await tenant.Admin.PostAsJsonAsync("/api/users", new
        {
            email,
            fullName = $"Usuario {role}",
            role,
            password = Password
        }, Json);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var client = factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password = Password }, Json);
        var result = await login.ReadAsync<LoginResult>(HttpStatusCode.OK);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", result.Token);

        return client;
    }

    public static async Task<ProductDto> CreateProductAsync(
        this HttpClient client, string sku, int stock, decimal unitPrice = 10m, int reorderPoint = 0)
    {
        var response = await client.PostAsJsonAsync("/api/products", new
        {
            sku,
            name = $"Producto {sku}",
            unitPrice,
            initialStock = stock,
            reorderPoint
        }, Json);

        return await response.ReadAsync<ProductDto>(HttpStatusCode.Created);
    }

    public static Task<HttpResponseMessage> CreateOrderAsync(
        this HttpClient client, params (Guid ProductId, int Quantity)[] lines) =>
        client.PostAsJsonAsync("/api/orders", new
        {
            customerName = "Cliente de prueba",
            lines = lines.Select(l => new { productId = l.ProductId, quantity = l.Quantity })
        }, Json);

    public static async Task<OrderDto> CreateOrderOkAsync(
        this HttpClient client, params (Guid ProductId, int Quantity)[] lines) =>
        await (await client.CreateOrderAsync(lines)).ReadAsync<OrderDto>(HttpStatusCode.Created);

    /// <summary>Ejecuta una transición (confirm, ship, deliver, cancel) y devuelve el pedido actualizado.</summary>
    public static async Task<OrderDto> TransitionAsync(this HttpClient client, Guid orderId, string action) =>
        await (await client.PostAsJsonAsync($"/api/orders/{orderId}/{action}", new { }, Json))
            .ReadAsync<OrderDto>(HttpStatusCode.OK);

    public static async Task<T> GetJsonAsync<T>(this HttpClient client, string url) =>
        await (await client.GetAsync(url)).ReadAsync<T>(HttpStatusCode.OK);

    /// <summary>Comprueba el código antes de leer; si no coincide, el fallo muestra la respuesta.</summary>
    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response, HttpStatusCode expected)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected,
            $"Se esperaba {(int)expected} y llegó {(int)response.StatusCode}: {body}");

        return JsonSerializer.Deserialize<T>(body, Json)!;
    }
}
