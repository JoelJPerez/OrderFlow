using OrderFlow.Domain.Common;

namespace OrderFlow.Application.Common.ReadModels.Reporting;

/// <summary>
/// Dimensión producto (SCD tipo 1: guarda solo la versión actual). Los productos
/// eliminados se conservan marcados para que sus ventas históricas sigan teniendo nombre.
/// </summary>
public class DimProduct : ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ProductId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public bool IsActive { get; set; }
    public bool IsDeleted { get; set; }

    /// <summary>ChangedAt del origen: el MERGE solo actualiza si cambió.</summary>
    public DateTime SourceStamp { get; set; }
    public DateTime SyncedAt { get; set; }
}
