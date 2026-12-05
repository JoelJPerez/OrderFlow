namespace OrderFlow.Application.Common.ReadModels.Reporting;

/// <summary>
/// Estado del ETL por stream (products, orders, movements): hasta qué ChangedAt del origen
/// se copió y cuándo terminó la última corrida. No pertenece a ningún tenant.
/// </summary>
public class SyncState
{
    public string Stream { get; set; } = string.Empty;
    public DateTime? Watermark { get; set; }
    public DateTime? LastSyncedAt { get; set; }
    public int LastRowsApplied { get; set; }
}
