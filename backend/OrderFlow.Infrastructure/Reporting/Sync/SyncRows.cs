using OrderFlow.Domain.Entities;

namespace OrderFlow.Infrastructure.Reporting.Sync;

// Filas tal como viajan en JSON a OPENJSON: los nombres coinciden con las columnas de rpt.
// IsDeleted viaja para que el MERGE borre (o marque) lo que se eliminó en el origen.

internal sealed record ProductRow(
    Guid TenantId, Guid ProductId, string Sku, string Name, decimal UnitPrice,
    bool IsActive, bool IsDeleted, DateTime SourceStamp);

internal sealed record OrderRow(
    Guid TenantId, Guid OrderId, string OrderNumber, OrderStatus Status, decimal Total,
    int Units, int LineCount, DateTime CreatedAt, DateTime? ConfirmedAt, DateTime? ShippedAt,
    DateTime? DeliveredAt, DateTime? CancelledAt, bool IsDeleted, DateTime SourceStamp,
    List<OrderLineRow> Lines);

internal sealed record OrderLineRow(
    Guid OrderLineId, Guid ProductId, string Sku, string ProductName, int Quantity, decimal UnitPrice);

internal sealed record MovementRow(
    Guid TenantId, Guid MovementId, Guid ProductId, InventoryMovementType Type, int QuantityChange,
    DateTime OccurredAt, Guid? OrderId, bool IsDeleted, DateTime SourceStamp);
