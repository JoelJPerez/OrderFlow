using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using OrderFlow.Application.Common.Interfaces;
using OrderFlow.Application.Common.ReadModels.Reporting;
using OrderFlow.Domain.Common;

namespace OrderFlow.Infrastructure.Reporting;

/// <summary>
/// Almacén analítico en SQL Server (esquema rpt, modelo estrella). La aplicación solo lo
/// lee; lo escribe ReportingSynchronizer con MERGE. Dos capas de aislamiento por tenant:
/// el filtro global de EF (igual que AppDbContext) y Row-Level Security en la base, que
/// recibe el tenant por SESSION_CONTEXT desde <see cref="TenantSessionContextInterceptor"/>.
/// </summary>
public class ReportingDbContext : DbContext, IReportingDbContext
{
    public const string Schema = "rpt";

    private readonly ITenantProvider _tenantProvider;

    public ReportingDbContext(DbContextOptions<ReportingDbContext> options, ITenantProvider tenantProvider)
        : base(options)
    {
        _tenantProvider = tenantProvider;
    }

    /// <summary>Tenant de la petición; el interceptor lo fija en la sesión de SQL Server.</summary>
    public Guid? TenantId => _tenantProvider.TenantId;

    // Solo lectura: sin seguimiento de cambios
    public IQueryable<DimDate> DimDates => Set<DimDate>().AsNoTracking();
    public IQueryable<DimProduct> DimProducts => Set<DimProduct>().AsNoTracking();
    public IQueryable<FactOrder> FactOrders => Set<FactOrder>().AsNoTracking();
    public IQueryable<FactOrderLine> FactOrderLines => Set<FactOrderLine>().AsNoTracking();
    public IQueryable<FactInventoryMovement> FactInventoryMovements => Set<FactInventoryMovement>().AsNoTracking();
    public IQueryable<SyncState> SyncStates => Set<SyncState>().AsNoTracking();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQL Server no guarda el Kind: todo lo que entra es UTC, así que lo que sale también
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcConverter>().HavePrecision(6);
        configurationBuilder.Properties<DateTime?>().HaveConversion<UtcConverter>().HavePrecision(6);
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<DimDate>(e =>
        {
            e.ToTable("DimDate");
            e.HasKey(d => d.DateKey);
            e.Property(d => d.DateKey).ValueGeneratedNever();
            e.HasIndex(d => d.Date).IsUnique();
        });

        modelBuilder.Entity<DimProduct>(e =>
        {
            e.ToTable("DimProduct");
            e.HasKey(p => new { p.TenantId, p.ProductId });
            e.Property(p => p.Sku).HasMaxLength(64);
            e.Property(p => p.Name).HasMaxLength(200);
        });

        modelBuilder.Entity<FactOrder>(e =>
        {
            e.ToTable("FactOrder");
            e.HasKey(o => new { o.TenantId, o.OrderId });
            e.Property(o => o.OrderNumber).HasMaxLength(32);
            e.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);

            e.Property(o => o.CreatedDateKey).HasComputedColumnSql(DateKey("CreatedAt"), stored: true);
            e.Property(o => o.DeliveredDateKey).HasComputedColumnSql(DateKey("DeliveredAt"), stored: true);
            e.Property(o => o.HoursToConfirm).HasComputedColumnSql(Hours("CreatedAt", "ConfirmedAt"), stored: true);
            e.Property(o => o.HoursToShip).HasComputedColumnSql(Hours("ConfirmedAt", "ShippedAt"), stored: true);
            e.Property(o => o.HoursInTransit).HasComputedColumnSql(Hours("ShippedAt", "DeliveredAt"), stored: true);
            e.Property(o => o.LeadTimeHours).HasComputedColumnSql(Hours("CreatedAt", "DeliveredAt"), stored: true);

            // Ventas por día de creación y fulfillment por día de entrega
            SqlServerIndexBuilderExtensions.IncludeProperties(
                e.HasIndex(o => new { o.TenantId, o.CreatedDateKey }),
                o => new { o.Status, o.Total, o.Units });
            SqlServerIndexBuilderExtensions.IncludeProperties(
                e.HasIndex(o => new { o.TenantId, o.DeliveredDateKey }),
                o => new { o.HoursToConfirm, o.HoursToShip, o.HoursInTransit, o.LeadTimeHours });
        });

        modelBuilder.Entity<FactOrderLine>(e =>
        {
            e.ToTable("FactOrderLine");
            e.HasKey(l => new { l.TenantId, l.OrderLineId });
            e.Property(l => l.Sku).HasMaxLength(64);
            e.Property(l => l.ProductName).HasMaxLength(200);
            e.Property(l => l.LineTotal)
             .HasComputedColumnSql("CAST([Quantity] * [UnitPrice] AS decimal(18, 2))", stored: true);
            SqlServerIndexBuilderExtensions.IncludeProperties(
                e.HasIndex(l => new { l.TenantId, l.OrderId }),
                l => new { l.ProductId, l.Quantity, l.LineTotal });
        });

        modelBuilder.Entity<FactInventoryMovement>(e =>
        {
            e.ToTable("FactInventoryMovement");
            e.HasKey(m => new { m.TenantId, m.MovementId });
            e.Property(m => m.Type).HasConversion<string>().HasMaxLength(20);
            e.Property(m => m.OccurredDateKey).HasComputedColumnSql(DateKey("OccurredAt"), stored: true);
            SqlServerIndexBuilderExtensions.IncludeProperties(
                e.HasIndex(m => new { m.TenantId, m.ProductId, m.OccurredDateKey }),
                m => new { m.Type, m.QuantityChange });
        });

        modelBuilder.Entity<SyncState>(e =>
        {
            e.ToTable("SyncState");
            e.HasKey(s => s.Stream);
            e.Property(s => s.Stream).HasMaxLength(50);
        });

        // Mismo filtro global por tenant que AppDbContext, aplicado por reflexión a toda tabla
        // ITenantScoped. Lee TenantId del contexto, así que se evalúa en cada consulta.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                     .Where(t => typeof(ITenantScoped).IsAssignableFrom(t.ClrType)))
        {
            typeof(ReportingDbContext)
                .GetMethod(nameof(SetTenantFilter), BindingFlags.NonPublic | BindingFlags.Instance)!
                .MakeGenericMethod(entityType.ClrType)
                .Invoke(this, [modelBuilder]);
        }
    }

    private void SetTenantFilter<T>(ModelBuilder modelBuilder) where T : class, ITenantScoped =>
        modelBuilder.Entity<T>().HasQueryFilter(e => TenantId != null && e.TenantId == TenantId);

    // AAAAMMDD, la misma clave que DimDate.DateKey
    private static string DateKey(string column) =>
        $"YEAR([{column}]) * 10000 + MONTH([{column}]) * 100 + DAY([{column}])";

    private static string Hours(string from, string to) =>
        $"CAST(DATEDIFF_BIG(SECOND, [{from}], [{to}]) AS float) / 3600.0";

    private sealed class UtcConverter() : ValueConverter<DateTime, DateTime>(
        v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
}
