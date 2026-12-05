using System.Data;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrderFlow.Infrastructure.Persistence;

namespace OrderFlow.Infrastructure.Reporting.Sync;

/// <summary>Resultado de una corrida: filas aplicadas por stream, o Skipped si otra la tenía.</summary>
public sealed record SyncResult(bool Skipped, IReadOnlyDictionary<string, int> RowsApplied)
{
    public int Total => RowsApplied.Values.Sum();
}

/// <summary>
/// Copia los datos operativos de PostgreSQL al almacén de SQL Server de forma incremental
/// e idempotente. Tres streams (productos, pedidos con sus líneas, movimientos de kardex),
/// cada uno con su watermark sobre ChangedAt:
/// <list type="number">
/// <item>Relee desde watermark − lookback, porque una transacción puede confirmar después de
/// que otra con una marca posterior ya se copió.</item>
/// <item>Recorre el origen por páginas con keyset (ChangedAt, Id), comparando tuplas en
/// PostgreSQL (los Guid se ordenan distinto en cada motor).</item>
/// <item>Aplica cada página con MERGE y avanza el watermark en la misma transacción.</item>
/// </list>
/// No depende del host: el worker lo llama cada cierto intervalo y los tests, a mano.
/// </summary>
public sealed class ReportingSynchronizer
{
    public const string ProductsStream = "products";
    public const string OrdersStream = "orders";
    public const string MovementsStream = "movements";

    private static readonly JsonSerializerOptions Json = new()
    {
        Converters = { new JsonStringEnumConverter(), new SqlDateTimeConverter() }
    };

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ReportingSyncOptions _options;
    private readonly TimeProvider _clock;
    private readonly ILogger<ReportingSynchronizer> _logger;
    private readonly string _connectionString;

    public ReportingSynchronizer(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        IOptions<ReportingSyncOptions> options,
        TimeProvider clock,
        ILogger<ReportingSynchronizer> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _clock = clock;
        _logger = logger;

        // Otro Application Name = otro pool: las conexiones marcadas para ver todos los
        // tenants nunca se mezclan con las de la API
        _connectionString = new SqlConnectionStringBuilder(configuration.GetConnectionString("Reporting"))
        {
            ApplicationName = "OrderFlow.ReportingSync"
        }.ConnectionString;
    }

    public async Task<SyncResult> SyncAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await ExecuteAsync(connection, null, SyncSql.MarkSyncSession, cancellationToken);

        // Con varias instancias de la API sincroniza solo una; si muere, el lock se libera
        // con su sesión y otra toma el relevo en el siguiente ciclo
        var lockResult = (int)(await ScalarAsync(connection, null, SyncSql.TryAcquireLock, cancellationToken))!;
        if (lockResult < 0)
        {
            _logger.LogDebug("Otra instancia está sincronizando reporting: se omite este ciclo.");
            return new SyncResult(true, new Dictionary<string, int>());
        }

        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var startedAt = _clock.GetUtcNow().UtcDateTime;

            var applied = new Dictionary<string, int>
            {
                [ProductsStream] = await SyncStreamAsync(connection, ProductsStream, SyncSql.MergeProducts, null,
                    (from, size) => ReadProducts(db, from, size), r => (r.SourceStamp, r.ProductId),
                    startedAt, cancellationToken),
                [OrdersStream] = await SyncStreamAsync(connection, OrdersStream, SyncSql.MergeOrders, SyncSql.MergeOrderLines,
                    (from, size) => ReadOrders(db, from, size), r => (r.SourceStamp, r.OrderId),
                    startedAt, cancellationToken),
                [MovementsStream] = await SyncStreamAsync(connection, MovementsStream, SyncSql.MergeMovements, null,
                    (from, size) => ReadMovements(db, from, size), r => (r.SourceStamp, r.MovementId),
                    startedAt, cancellationToken)
            };

            return new SyncResult(false, applied);
        }
        finally
        {
            // CancellationToken.None: el lock se libera aunque la corrida se haya cancelado
            if (connection.State == ConnectionState.Open)
                await ExecuteAsync(connection, null, SyncSql.ReleaseLock, CancellationToken.None);
        }
    }

    private async Task<int> SyncStreamAsync<TRow>(
        SqlConnection connection,
        string stream,
        string mergeSql,
        string? childMergeSql,
        Func<Cursor?, int, Task<List<TRow>>> readPage,
        Func<TRow, (DateTime Stamp, Guid Id)> keyOf,
        DateTime startedAt,
        CancellationToken cancellationToken)
    {
        var watermark = await ReadWatermarkAsync(connection, stream, cancellationToken);
        // El cursor arranca justo antes de watermark − lookback (Guid.Empty es el menor uuid)
        Cursor? cursor = watermark is { } w ? new Cursor(w - _options.Lookback, Guid.Empty) : null;
        var applied = 0;

        while (true)
        {
            var page = await readPage(cursor, _options.BatchSize);
            if (page.Count == 0) break;

            var payload = JsonSerializer.Serialize(page, Json);
            var last = keyOf(page[^1]);
            var pageMax = page.Max(r => keyOf(r).Stamp);

            await using (var tx = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken))
            {
                applied += await MergeAsync(connection, tx, mergeSql, payload, startedAt, cancellationToken);
                if (childMergeSql is not null)
                    applied += await MergeAsync(connection, tx, childMergeSql, payload, startedAt, cancellationToken);

                await ExecuteAsync(connection, tx, SyncSql.AdvanceWatermark, cancellationToken,
                    ("@stream", stream), ("@watermark", pageMax));
                await tx.CommitAsync(cancellationToken);
            }

            cursor = new Cursor(last.Stamp, last.Id);
            if (page.Count < _options.BatchSize) break;
        }

        await ExecuteAsync(connection, null, SyncSql.CompleteRun, cancellationToken,
            ("@stream", stream), ("@startedAt", startedAt), ("@applied", applied));

        if (applied > 0)
            _logger.LogInformation("Reporting: {Stream} aplicó {Rows} filas.", stream, applied);

        return applied;
    }

    // ---- Lectura del origen: sin filtros globales (no hay tenant y hacen falta los borrados) ----

    private static Task<List<ProductRow>> ReadProducts(AppDbContext db, Cursor? from, int size)
    {
        var query = db.Products.IgnoreQueryFilters().AsNoTracking();
        if (from is { } c)
            query = query.Where(p => EF.Functions.GreaterThan(
                ValueTuple.Create(p.ChangedAt, p.Id), ValueTuple.Create(c.Stamp, c.Id)));

        return query
            .OrderBy(p => p.ChangedAt).ThenBy(p => p.Id)
            .Take(size)
            .Select(p => new ProductRow(p.TenantId, p.Id, p.Sku, p.Name, p.UnitPrice, p.IsActive,
                p.IsDeleted, p.ChangedAt))
            .ToListAsync();
    }

    // El agregado es la unidad de sync: las líneas solo cambian junto con su pedido
    private static Task<List<OrderRow>> ReadOrders(AppDbContext db, Cursor? from, int size)
    {
        var query = db.Orders.IgnoreQueryFilters().AsNoTracking();
        if (from is { } c)
            query = query.Where(o => EF.Functions.GreaterThan(
                ValueTuple.Create(o.ChangedAt, o.Id), ValueTuple.Create(c.Stamp, c.Id)));

        return query
            .OrderBy(o => o.ChangedAt).ThenBy(o => o.Id)
            .Take(size)
            .Select(o => new OrderRow(o.TenantId, o.Id, o.OrderNumber, o.Status, o.Total,
                o.Items.Where(i => !i.IsDeleted).Sum(i => i.Quantity),
                o.Items.Count(i => !i.IsDeleted),
                o.CreatedAt, o.ConfirmedAt, o.ShippedAt, o.DeliveredAt, o.CancelledAt, o.IsDeleted, o.ChangedAt,
                o.Items.Where(i => !i.IsDeleted)
                    .Select(i => new OrderLineRow(i.Id, i.ProductId, i.Sku, i.ProductName, i.Quantity, i.UnitPrice))
                    .ToList()))
            .ToListAsync();
    }

    private static Task<List<MovementRow>> ReadMovements(AppDbContext db, Cursor? from, int size)
    {
        var query = db.InventoryMovements.IgnoreQueryFilters().AsNoTracking();
        if (from is { } c)
            query = query.Where(m => EF.Functions.GreaterThan(
                ValueTuple.Create(m.ChangedAt, m.Id), ValueTuple.Create(c.Stamp, c.Id)));

        return query
            .OrderBy(m => m.ChangedAt).ThenBy(m => m.Id)
            .Take(size)
            .Select(m => new MovementRow(m.TenantId, m.Id, m.InventoryItem.ProductId, m.Type, m.QuantityChange,
                m.OccurredAt, m.OrderId, m.IsDeleted, m.ChangedAt))
            .ToListAsync();
    }

    // ---- Escritura en SQL Server ----

    private static async Task<DateTime?> ReadWatermarkAsync(
        SqlConnection connection, string stream, CancellationToken cancellationToken)
    {
        var value = await ScalarAsync(connection, null, SyncSql.ReadWatermark, cancellationToken, ("@stream", stream));
        // datetime2 vuelve sin Kind; Npgsql exige UTC para timestamptz
        return value is DateTime watermark ? DateTime.SpecifyKind(watermark, DateTimeKind.Utc) : null;
    }

    private static async Task<int> MergeAsync(
        SqlConnection connection, SqlTransaction tx, string sql, string payload, DateTime now,
        CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand(sql, connection, tx);
        command.Parameters.Add(new SqlParameter("@rows", SqlDbType.NVarChar, -1) { Value = payload });
        command.Parameters.Add(new SqlParameter("@now", SqlDbType.DateTime2) { Value = now, Scale = 6 });
        return (int)(await command.ExecuteScalarAsync(cancellationToken))!;
    }

    private static async Task<object?> ScalarAsync(
        SqlConnection connection, SqlTransaction? tx, string sql, CancellationToken cancellationToken,
        params (string Name, object Value)[] parameters)
    {
        await using var command = Command(connection, tx, sql, parameters);
        var value = await command.ExecuteScalarAsync(cancellationToken);
        return value is DBNull ? null : value;
    }

    private static async Task ExecuteAsync(
        SqlConnection connection, SqlTransaction? tx, string sql, CancellationToken cancellationToken,
        params (string Name, object Value)[] parameters)
    {
        await using var command = Command(connection, tx, sql, parameters);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static SqlCommand Command(
        SqlConnection connection, SqlTransaction? tx, string sql, (string Name, object Value)[] parameters)
    {
        var command = new SqlCommand(sql, connection, tx);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.Add(value is DateTime dateTime
                ? new SqlParameter(name, SqlDbType.DateTime2) { Value = dateTime, Scale = 6 }
                : new SqlParameter(name, value));
        }

        return command;
    }

    private readonly record struct Cursor(DateTime Stamp, Guid Id);

    /// <summary>
    /// Fechas UTC sin sufijo "Z" y con microsegundos: OPENJSON las convierte a datetime2(6)
    /// sin pérdida, así SourceStamp se compara exacto con el ChangedAt de PostgreSQL.
    /// </summary>
    private sealed class SqlDateTimeConverter : JsonConverter<DateTime>
    {
        public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            throw new NotSupportedException();

        public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.ffffff", CultureInfo.InvariantCulture));
    }
}
