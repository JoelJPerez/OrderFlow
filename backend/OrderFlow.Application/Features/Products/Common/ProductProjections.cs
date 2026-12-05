using System.Linq.Expressions;
using OrderFlow.Domain.Entities;

namespace OrderFlow.Application.Features.Products.Common;

/// <summary>
/// Expresiones del lado de lectura, traducibles a SQL. La regla de stock bajo replica
/// InventoryItem.IsLowStock porque EF Core no traduce propiedades calculadas de la entidad;
/// los tests de dominio cubren una y los de integración la otra.
/// </summary>
public static class ProductProjections
{
    public static readonly Expression<Func<Product, bool>> IsLowStock = p =>
        p.Inventory!.QuantityOnHand - p.Inventory.QuantityReserved <= p.Inventory.ReorderPoint;

    public static readonly Expression<Func<Product, ProductDto>> ToDto = p => new ProductDto(
        p.Id, p.Sku, p.Name, p.Description,
        p.UnitPrice, p.IsActive,
        p.Inventory!.QuantityOnHand,
        p.Inventory.QuantityReserved,
        p.Inventory.QuantityOnHand - p.Inventory.QuantityReserved,
        p.Inventory.ReorderPoint,
        p.Inventory.QuantityOnHand - p.Inventory.QuantityReserved <= p.Inventory.ReorderPoint);
}
