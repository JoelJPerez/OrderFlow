namespace OrderFlow.Infrastructure.Reporting.Sync;

/// <summary>Sección "Reporting:Sync" de la configuración.</summary>
public sealed class ReportingSyncOptions
{
    public const string Section = "Reporting:Sync";

    /// <summary>Si es false el worker no arranca (los tests llaman a SyncAsync a mano).</summary>
    public bool Enabled { get; set; } = true;

    public TimeSpan Interval { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Cuánto antes del watermark vuelve a leer cada corrida. Cubre las transacciones que
    /// confirman después de que otra con una marca posterior ya se copió.
    /// </summary>
    public TimeSpan Lookback { get; set; } = TimeSpan.FromMinutes(5);

    public int BatchSize { get; set; } = 1000;
}
