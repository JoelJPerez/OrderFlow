using OrderFlow.Domain.Common;
using OrderFlow.Domain.Entities;

namespace OrderFlow.Application.Common.ReadModels.Reporting;

/// <summary>
/// Hecho de pedidos como snapshot acumulativo: una fila por pedido que se actualiza a
/// medida que avanza (confirmado, despachado, entregado). Las claves de fecha y las
/// duraciones de cada etapa son columnas calculadas persistidas: el sync copia los datos
/// tal cual y el esquema deriva las métricas.
/// </summary>
public class FactOrder : ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid OrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public OrderStatus Status { get; set; }
    public decimal Total { get; set; }
    public int Units { get; set; }
    public int LineCount { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public DateTime? ShippedAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public DateTime? CancelledAt { get; set; }

    // Calculadas en SQL Server
    public int CreatedDateKey { get; private set; }
    public int? DeliveredDateKey { get; private set; }
    public double? HoursToConfirm { get; private set; }
    public double? HoursToShip { get; private set; }
    public double? HoursInTransit { get; private set; }
    public double? LeadTimeHours { get; private set; }

    public DateTime SourceStamp { get; set; }
    public DateTime SyncedAt { get; set; }
}
