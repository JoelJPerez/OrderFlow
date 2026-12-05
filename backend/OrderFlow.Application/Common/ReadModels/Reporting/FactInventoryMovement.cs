using OrderFlow.Domain.Common;
using OrderFlow.Domain.Entities;

namespace OrderFlow.Application.Common.ReadModels.Reporting;

/// <summary>
/// Hecho transaccional del kardex: un movimiento físico de inventario. Con el saldo antes
/// del rango y estos movimientos se reconstruye el stock de cualquier día, así que la
/// rotación no necesita una tabla de snapshots diarios.
/// </summary>
public class FactInventoryMovement : ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid MovementId { get; set; }
    public Guid ProductId { get; set; }
    public InventoryMovementType Type { get; set; }
    public int QuantityChange { get; set; }
    public DateTime OccurredAt { get; set; }
    public Guid? OrderId { get; set; }

    /// <summary>Calculada en SQL Server: AAAAMMDD de OccurredAt.</summary>
    public int OccurredDateKey { get; private set; }

    public DateTime SourceStamp { get; set; }
    public DateTime SyncedAt { get; set; }
}
