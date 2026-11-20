using OrderFlow.Domain.Common;

namespace OrderFlow.Domain.Entities;

public class OrderItem : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }

    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;

    // Snapshots al momento del pedido: si el producto cambia de nombre o precio
    // (o se elimina), el histórico del pedido no se altera.
    public string Sku { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }
    public decimal LineTotal => Quantity * UnitPrice;
}
