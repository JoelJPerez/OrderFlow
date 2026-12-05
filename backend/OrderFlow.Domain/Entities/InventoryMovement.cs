using OrderFlow.Domain.Common;

namespace OrderFlow.Domain.Entities;

/// <summary>
/// Movimiento físico de inventario (kardex). Solo lo crean los métodos de InventoryItem,
/// así que la suma de los movimientos de un producto siempre es igual a su QuantityOnHand:
/// el saldo sirve para leer rápido y el diario guarda la historia. Las reservas no son
/// movimientos físicos y no se registran aquí.
/// </summary>
public class InventoryMovement : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }

    public Guid InventoryItemId { get; set; }
    public InventoryItem InventoryItem { get; set; } = null!;

    public InventoryMovementType Type { get; set; }

    /// <summary>Con signo: positivo entra a bodega, negativo sale.</summary>
    public int QuantityChange { get; set; }

    /// <summary>Momento de negocio del movimiento (UTC), el mismo que recibe el método de dominio.</summary>
    public DateTime OccurredAt { get; set; }

    /// <summary>Pedido que originó el despacho; nulo en saldos iniciales y ajustes.</summary>
    public Guid? OrderId { get; set; }
}

public enum InventoryMovementType
{
    Opening,     // saldo inicial al dar de alta el producto
    Adjustment,  // ajuste manual: entrada de mercancía (+) o merma (-)
    Shipment     // despacho de un pedido (-)
}
