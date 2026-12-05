using OrderFlow.Domain.Entities;

namespace OrderFlow.Domain.Tests;

/// <summary>Constructores de entidades en memoria para los tests de dominio.</summary>
internal static class TestData
{
    public static readonly DateTime Now = new(2026, 12, 4, 15, 0, 0, DateTimeKind.Utc);

    public static Product Product(
        string sku = "SKU-1", int onHand = 100, decimal unitPrice = 10m, bool isActive = true) => new()
    {
        Sku = sku,
        Name = $"Producto {sku}",
        UnitPrice = unitPrice,
        IsActive = isActive,
        Inventory = new InventoryItem { QuantityOnHand = onHand }
    };

    public static Order DraftOrder(params (Product Product, int Quantity)[] lines)
    {
        var order = new Order { OrderNumber = "ORD-000001", CustomerName = "Constructora Horizonte" };
        foreach (var (product, quantity) in lines)
            order.AddLine(product, quantity);

        return order;
    }
}
