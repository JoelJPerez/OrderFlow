using OrderFlow.Domain.Common;

namespace OrderFlow.Application.Common.ReadModels.Reporting;

/// <summary>
/// Hecho transaccional de líneas de pedido. Guarda el snapshot de SKU, nombre y precio de
/// la venta; los reportes muestran el nombre actual de DimProduct y caen al snapshot si falta.
/// </summary>
public class FactOrderLine : ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid OrderLineId { get; set; }
    public Guid OrderId { get; set; }
    public Guid ProductId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }

    /// <summary>Calculada en SQL Server: Quantity × UnitPrice.</summary>
    public decimal LineTotal { get; private set; }

    public DateTime SourceStamp { get; set; }
    public DateTime SyncedAt { get; set; }
}
