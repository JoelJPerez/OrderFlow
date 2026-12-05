using OrderFlow.Domain.Entities;

namespace OrderFlow.Application.Features.Products.Common;

public record ProductDto(
    Guid Id,
    string Sku,
    string Name,
    string? Description,
    decimal UnitPrice,
    bool IsActive,
    int QuantityOnHand,
    int QuantityReserved,
    int QuantityAvailable,
    int ReorderPoint,
    bool IsLowStock)
{
    /// <summary>Mapeo desde la entidad cargada con su inventario (lo usan los comandos).</summary>
    public static ProductDto FromEntity(Product product)
    {
        var inventory = product.Inventory
            ?? throw new InvalidOperationException($"El inventario del producto '{product.Sku}' no está cargado.");

        return new ProductDto(
            product.Id, product.Sku, product.Name, product.Description,
            product.UnitPrice, product.IsActive,
            inventory.QuantityOnHand,
            inventory.QuantityReserved,
            inventory.QuantityAvailable,
            inventory.ReorderPoint,
            inventory.IsLowStock);
    }
}
