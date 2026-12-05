using OrderFlow.Domain.Common;

namespace OrderFlow.Domain.Entities;

/// <summary>
/// Inventario con modelo ATP (available-to-promise):
/// - QuantityOnHand: unidades físicas en bodega.
/// - QuantityReserved: unidades comprometidas con pedidos que aún no se despachan.
/// - QuantityAvailable: lo que todavía se le puede prometer a un pedido nuevo.
/// - ReorderPoint: con lo disponible en este nivel o menos, el producto está en stock bajo.
/// Invariante: 0 &lt;= QuantityReserved &lt;= QuantityOnHand.
/// </summary>
public class InventoryItem : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }

    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int QuantityOnHand { get; set; }
    public int QuantityReserved { get; set; }

    /// <summary>
    /// Token de concurrencia optimista. En Postgres se mapea a la columna de sistema
    /// xmin, que cambia con cada UPDATE: si dos peticiones modifican el mismo
    /// inventario a la vez, el segundo SaveChanges falla en vez de pisar al primero.
    /// </summary>
    public uint RowVersion { get; set; }

    public int QuantityAvailable => QuantityOnHand - QuantityReserved;

    /// <summary>
    /// Punto de reorden por producto: 5 taladros no equivalen a 5 cajas de cinta. Se compara
    /// contra lo disponible y no contra lo físico, porque lo reservado ya está prometido.
    /// </summary>
    public int ReorderPoint { get; set; }

    public bool IsLowStock => QuantityAvailable <= ReorderPoint;

    /// <summary>
    /// Kardex del producto: cada cambio del stock físico deja un movimiento. Se agrega aquí y
    /// EF lo inserta junto con el saldo, sin necesidad de cargar los movimientos anteriores.
    /// </summary>
    public ICollection<InventoryMovement> Movements { get; set; } = new List<InventoryMovement>();

    /// <summary>
    /// Saldo inicial al dar de alta el producto. Se registra una sola vez, sobre un inventario
    /// vacío; un stock inicial de cero no deja movimiento.
    /// </summary>
    public void RegisterOpeningStock(int quantity, DateTime utcNow)
    {
        if (quantity < 0)
            throw new DomainException("El stock inicial no puede ser negativo.");
        if (QuantityOnHand != 0 || Movements.Count > 0)
            throw new DomainException("El stock inicial solo se registra una vez, al dar de alta el producto.");
        if (quantity == 0)
            return;

        QuantityOnHand = quantity;
        Record(InventoryMovementType.Opening, quantity, utcNow);
    }

    public void SetReorderPoint(int reorderPoint)
    {
        if (reorderPoint < 0)
            throw new DomainException("El punto de reorden no puede ser negativo.");

        ReorderPoint = reorderPoint;
    }

    public bool TryReserve(int quantity)
    {
        if (quantity <= 0 || QuantityAvailable < quantity) return false;
        QuantityReserved += quantity;
        return true;
    }

    /// <summary>Libera una reserva: el pedido se canceló antes del despacho.</summary>
    public void ReleaseReservation(int quantity)
    {
        EnsurePositive(quantity);
        if (quantity > QuantityReserved)
            throw new DomainException(
                $"No se pueden liberar {quantity} unidades: solo hay {QuantityReserved} reservadas.");

        QuantityReserved -= quantity;
    }

    /// <summary>Convierte una reserva en salida física de bodega: el pedido se despachó.</summary>
    public void CommitReservation(int quantity, DateTime utcNow, Guid orderId)
    {
        EnsurePositive(quantity);
        if (quantity > QuantityReserved)
            throw new DomainException(
                $"No se pueden despachar {quantity} unidades: solo hay {QuantityReserved} reservadas.");

        QuantityReserved -= quantity;
        QuantityOnHand -= quantity;
        Record(InventoryMovementType.Shipment, -quantity, utcNow, orderId);
    }

    /// <summary>
    /// Ajuste manual de existencias: positivo = entrada de mercancía, negativo = merma.
    /// Nunca puede dejar el stock físico por debajo de lo ya reservado para pedidos.
    /// </summary>
    public void AdjustStock(int quantityChange, DateTime utcNow)
    {
        if (quantityChange == 0)
            throw new DomainException("El ajuste de stock no puede ser cero.");

        var newOnHand = QuantityOnHand + quantityChange;
        if (newOnHand < QuantityReserved)
            throw new DomainException(
                $"El ajuste dejaría {newOnHand} unidades en bodega, menos que las " +
                $"{QuantityReserved} reservadas para pedidos abiertos.");

        QuantityOnHand = newOnHand;
        Record(InventoryMovementType.Adjustment, quantityChange, utcNow);
    }

    private void Record(InventoryMovementType type, int quantityChange, DateTime utcNow, Guid? orderId = null) =>
        Movements.Add(new InventoryMovement
        {
            // En un alta el TenantId aún está vacío: AppDbContext lo asigna al guardar
            TenantId = TenantId,
            InventoryItemId = Id,
            InventoryItem = this,
            Type = type,
            QuantityChange = quantityChange,
            OccurredAt = utcNow,
            OrderId = orderId
        });

    private static void EnsurePositive(int quantity)
    {
        if (quantity <= 0)
            throw new DomainException("La cantidad debe ser mayor que cero.");
    }
}
