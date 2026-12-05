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
    public void CommitReservation(int quantity)
    {
        EnsurePositive(quantity);
        if (quantity > QuantityReserved)
            throw new DomainException(
                $"No se pueden despachar {quantity} unidades: solo hay {QuantityReserved} reservadas.");

        QuantityReserved -= quantity;
        QuantityOnHand -= quantity;
    }

    /// <summary>
    /// Ajuste manual de existencias: positivo = entrada de mercancía, negativo = merma.
    /// Nunca puede dejar el stock físico por debajo de lo ya reservado para pedidos.
    /// </summary>
    public void AdjustStock(int quantityChange)
    {
        if (quantityChange == 0)
            throw new DomainException("El ajuste de stock no puede ser cero.");

        var newOnHand = QuantityOnHand + quantityChange;
        if (newOnHand < QuantityReserved)
            throw new DomainException(
                $"El ajuste dejaría {newOnHand} unidades en bodega, menos que las " +
                $"{QuantityReserved} reservadas para pedidos abiertos.");

        QuantityOnHand = newOnHand;
    }

    private static void EnsurePositive(int quantity)
    {
        if (quantity <= 0)
            throw new DomainException("La cantidad debe ser mayor que cero.");
    }
}
