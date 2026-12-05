namespace OrderFlow.Infrastructure.Reporting.Sync;

/// <summary>
/// Carga idempotente: cada lote llega como un solo parámetro JSON y un MERGE por (TenantId,
/// Id de origen) inserta lo nuevo, actualiza solo lo que cambió (SourceStamp distinto) y borra
/// lo eliminado. Releer el mismo lote no aplica ninguna fila. No hace falta HOLDLOCK: el
/// applock de la sesión garantiza un único escritor.
/// </summary>
internal static class SyncSql
{
    public const string MergeProducts = """
        MERGE rpt.DimProduct AS t
        USING OPENJSON(@rows) WITH (
            TenantId uniqueidentifier, ProductId uniqueidentifier, Sku nvarchar(64), Name nvarchar(200),
            UnitPrice decimal(18, 2), IsActive bit, IsDeleted bit, SourceStamp datetime2(6)) AS s
        ON t.TenantId = s.TenantId AND t.ProductId = s.ProductId
        WHEN MATCHED AND t.SourceStamp <> s.SourceStamp THEN
            UPDATE SET Sku = s.Sku, Name = s.Name, UnitPrice = s.UnitPrice, IsActive = s.IsActive,
                       IsDeleted = s.IsDeleted, SourceStamp = s.SourceStamp, SyncedAt = @now
        WHEN NOT MATCHED BY TARGET THEN
            INSERT (TenantId, ProductId, Sku, Name, UnitPrice, IsActive, IsDeleted, SourceStamp, SyncedAt)
            VALUES (s.TenantId, s.ProductId, s.Sku, s.Name, s.UnitPrice, s.IsActive, s.IsDeleted, s.SourceStamp, @now);
        SELECT @@ROWCOUNT;
        """;

    public const string MergeOrders = """
        MERGE rpt.FactOrder AS t
        USING OPENJSON(@rows) WITH (
            TenantId uniqueidentifier, OrderId uniqueidentifier, OrderNumber nvarchar(32), Status nvarchar(20),
            Total decimal(18, 2), Units int, LineCount int, CreatedAt datetime2(6), ConfirmedAt datetime2(6),
            ShippedAt datetime2(6), DeliveredAt datetime2(6), CancelledAt datetime2(6), IsDeleted bit,
            SourceStamp datetime2(6)) AS s
        ON t.TenantId = s.TenantId AND t.OrderId = s.OrderId
        WHEN MATCHED AND s.IsDeleted = 1 THEN DELETE
        WHEN MATCHED AND t.SourceStamp <> s.SourceStamp THEN
            UPDATE SET OrderNumber = s.OrderNumber, Status = s.Status, Total = s.Total, Units = s.Units,
                       LineCount = s.LineCount, CreatedAt = s.CreatedAt, ConfirmedAt = s.ConfirmedAt,
                       ShippedAt = s.ShippedAt, DeliveredAt = s.DeliveredAt, CancelledAt = s.CancelledAt,
                       SourceStamp = s.SourceStamp, SyncedAt = @now
        WHEN NOT MATCHED BY TARGET AND s.IsDeleted = 0 THEN
            INSERT (TenantId, OrderId, OrderNumber, Status, Total, Units, LineCount, CreatedAt, ConfirmedAt,
                    ShippedAt, DeliveredAt, CancelledAt, SourceStamp, SyncedAt)
            VALUES (s.TenantId, s.OrderId, s.OrderNumber, s.Status, s.Total, s.Units, s.LineCount, s.CreatedAt,
                    s.ConfirmedAt, s.ShippedAt, s.DeliveredAt, s.CancelledAt, s.SourceStamp, @now);
        SELECT @@ROWCOUNT;
        """;

    // El pedido y sus líneas viajan juntos: el destino se limita a las líneas de los pedidos
    // del lote, así una línea que ya no existe (o un pedido eliminado) se borra sin tocar el resto.
    public const string MergeOrderLines = """
        WITH target AS (
            SELECT l.*
            FROM rpt.FactOrderLine AS l
            WHERE EXISTS (SELECT 1 FROM OPENJSON(@rows) WITH (TenantId uniqueidentifier, OrderId uniqueidentifier) AS b
                          WHERE b.TenantId = l.TenantId AND b.OrderId = l.OrderId)
        )
        MERGE target AS t
        USING (
            SELECT o.TenantId, o.OrderId, o.SourceStamp, l.OrderLineId, l.ProductId, l.Sku, l.ProductName,
                   l.Quantity, l.UnitPrice
            FROM OPENJSON(@rows) WITH (
                TenantId uniqueidentifier, OrderId uniqueidentifier, IsDeleted bit, SourceStamp datetime2(6),
                Lines nvarchar(max) AS JSON) AS o
            CROSS APPLY OPENJSON(o.Lines) WITH (
                OrderLineId uniqueidentifier, ProductId uniqueidentifier, Sku nvarchar(64),
                ProductName nvarchar(200), Quantity int, UnitPrice decimal(18, 2)) AS l
            WHERE o.IsDeleted = 0) AS s
        ON t.TenantId = s.TenantId AND t.OrderLineId = s.OrderLineId
        WHEN MATCHED AND t.SourceStamp <> s.SourceStamp THEN
            UPDATE SET ProductId = s.ProductId, Sku = s.Sku, ProductName = s.ProductName, Quantity = s.Quantity,
                       UnitPrice = s.UnitPrice, SourceStamp = s.SourceStamp, SyncedAt = @now
        WHEN NOT MATCHED BY TARGET THEN
            INSERT (TenantId, OrderLineId, OrderId, ProductId, Sku, ProductName, Quantity, UnitPrice, SourceStamp, SyncedAt)
            VALUES (s.TenantId, s.OrderLineId, s.OrderId, s.ProductId, s.Sku, s.ProductName, s.Quantity, s.UnitPrice,
                    s.SourceStamp, @now)
        WHEN NOT MATCHED BY SOURCE THEN DELETE;
        SELECT @@ROWCOUNT;
        """;

    public const string MergeMovements = """
        MERGE rpt.FactInventoryMovement AS t
        USING OPENJSON(@rows) WITH (
            TenantId uniqueidentifier, MovementId uniqueidentifier, ProductId uniqueidentifier, Type nvarchar(20),
            QuantityChange int, OccurredAt datetime2(6), OrderId uniqueidentifier, IsDeleted bit,
            SourceStamp datetime2(6)) AS s
        ON t.TenantId = s.TenantId AND t.MovementId = s.MovementId
        WHEN MATCHED AND s.IsDeleted = 1 THEN DELETE
        WHEN MATCHED AND t.SourceStamp <> s.SourceStamp THEN
            UPDATE SET ProductId = s.ProductId, Type = s.Type, QuantityChange = s.QuantityChange,
                       OccurredAt = s.OccurredAt, OrderId = s.OrderId, SourceStamp = s.SourceStamp, SyncedAt = @now
        WHEN NOT MATCHED BY TARGET AND s.IsDeleted = 0 THEN
            INSERT (TenantId, MovementId, ProductId, Type, QuantityChange, OccurredAt, OrderId, SourceStamp, SyncedAt)
            VALUES (s.TenantId, s.MovementId, s.ProductId, s.Type, s.QuantityChange, s.OccurredAt, s.OrderId,
                    s.SourceStamp, @now);
        SELECT @@ROWCOUNT;
        """;

    // El watermark nunca retrocede: con el lookback se releen filas anteriores a él
    public const string AdvanceWatermark = """
        MERGE rpt.SyncState AS t
        USING (SELECT @stream AS Stream) AS s ON t.Stream = s.Stream
        WHEN MATCHED AND (t.Watermark IS NULL OR t.Watermark < @watermark) THEN
            UPDATE SET Watermark = @watermark
        WHEN NOT MATCHED THEN
            INSERT (Stream, Watermark, LastSyncedAt, LastRowsApplied) VALUES (@stream, @watermark, NULL, 0);
        """;

    public const string CompleteRun = """
        MERGE rpt.SyncState AS t
        USING (SELECT @stream AS Stream) AS s ON t.Stream = s.Stream
        WHEN MATCHED THEN
            UPDATE SET LastSyncedAt = @startedAt, LastRowsApplied = @applied
        WHEN NOT MATCHED THEN
            INSERT (Stream, Watermark, LastSyncedAt, LastRowsApplied) VALUES (@stream, NULL, @startedAt, @applied);
        """;

    public const string ReadWatermark = "SELECT Watermark FROM rpt.SyncState WHERE Stream = @stream;";

    // Marca la sesión del sync: la política de RLS la deja ver (y escribir) todas las filas
    public const string MarkSyncSession =
        "EXEC sys.sp_set_session_context @key = N'ReportingSync', @value = 1, @read_only = 1;";

    // Lock de la sesión, sin espera: si otra instancia ya sincroniza, esta corrida se salta
    public const string TryAcquireLock = """
        DECLARE @result int;
        EXEC @result = sys.sp_getapplock @Resource = N'OrderFlow.ReportingSync', @LockMode = 'Exclusive',
                                         @LockOwner = 'Session', @LockTimeout = 0;
        SELECT @result;
        """;

    public const string ReleaseLock =
        "EXEC sys.sp_releaseapplock @Resource = N'OrderFlow.ReportingSync', @LockOwner = 'Session';";
}
