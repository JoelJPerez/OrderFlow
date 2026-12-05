using OrderFlow.Application.Common.ReadModels.Reporting;

namespace OrderFlow.Application.Common.Interfaces;

/// <summary>
/// Almacén analítico en SQL Server (esquema rpt), alimentado por el sync desde PostgreSQL.
/// Solo lectura para la aplicación. Las tablas con tenant tienen el mismo filtro global que
/// AppDbContext y, debajo, Row-Level Security: los handlers nunca filtran por TenantId.
/// </summary>
public interface IReportingDbContext
{
    IQueryable<DimDate> DimDates { get; }
    IQueryable<DimProduct> DimProducts { get; }
    IQueryable<FactOrder> FactOrders { get; }
    IQueryable<FactOrderLine> FactOrderLines { get; }
    IQueryable<FactInventoryMovement> FactInventoryMovements { get; }
    IQueryable<SyncState> SyncStates { get; }
}
