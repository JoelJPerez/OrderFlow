using Microsoft.EntityFrameworkCore;
using Npgsql;
using OrderFlow.Application.Common.Exceptions;
using OrderFlow.Application.Common.Interfaces;
using OrderFlow.Application.Common.ReadModels;
using OrderFlow.Domain.Common;
using OrderFlow.Domain.Entities;

namespace OrderFlow.Infrastructure.Persistence;

public class AppDbContext : DbContext, IAppDbContext
{
    private readonly ITenantProvider _tenantProvider;

    public AppDbContext(DbContextOptions<AppDbContext> options, ITenantProvider tenantProvider)
        : base(options)
    {
        _tenantProvider = tenantProvider;
    }

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<InventoryMovement> InventoryMovements => Set<InventoryMovement>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderDailyStat> OrderDailyStats => Set<OrderDailyStat>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ---- Configuración de entidades ----

        modelBuilder.Entity<Tenant>(e =>
        {
            e.HasIndex(t => t.Slug).IsUnique();
            e.Property(t => t.Name).HasMaxLength(200).IsRequired();
            e.Property(t => t.Slug).HasMaxLength(100).IsRequired();
        });

        modelBuilder.Entity<User>(e =>
        {
            // Email único GLOBAL (el login busca solo por email). Índice filtrado: un
            // usuario eliminado (soft delete) no bloquea reutilizar su email.
            e.HasIndex(u => u.Email).IsUnique().HasFilter("\"IsDeleted\" = false");
            e.Property(u => u.Email).HasMaxLength(320).IsRequired();
            e.Property(u => u.FullName).HasMaxLength(200).IsRequired();
            e.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);
        });

        modelBuilder.Entity<Product>(e =>
        {
            // SKU único por tenant, ignorando productos eliminados (soft delete)
            e.HasIndex(p => new { p.TenantId, p.Sku }).IsUnique().HasFilter("\"IsDeleted\" = false");
            e.Property(p => p.Sku).HasMaxLength(64).IsRequired();
            e.Property(p => p.Name).HasMaxLength(200).IsRequired();
            e.Property(p => p.UnitPrice).HasPrecision(18, 2);
            // Keyset del sync incremental hacia reporting
            e.HasIndex(p => new { p.ChangedAt, p.Id });
        });

        modelBuilder.Entity<InventoryItem>(e =>
        {
            e.HasIndex(i => new { i.TenantId, i.ProductId }).IsUnique();
            e.HasOne(i => i.Product)
             .WithOne(p => p.Inventory)
             .HasForeignKey<InventoryItem>(i => i.ProductId);

            // uint + IsRowVersion → Npgsql lo mapea a la columna de sistema xmin
            // (no crea columna nueva): concurrencia optimista sin costo de almacenamiento.
            e.Property(i => i.RowVersion).IsRowVersion();
        });

        modelBuilder.Entity<InventoryMovement>(e =>
        {
            // Kardex: solo inserciones. El índice sirve a la historia de un producto por fecha.
            e.HasIndex(m => new { m.TenantId, m.InventoryItemId, m.OccurredAt });
            e.HasIndex(m => new { m.ChangedAt, m.Id });
            // El dominio agrega movimientos a un inventario ya cargado y el Id viene asignado
            // desde BaseEntity: sin esto EF los tomaría como filas existentes (UPDATE → 409)
            e.Property(m => m.Id).ValueGeneratedNever();
            e.Property(m => m.Type).HasConversion<string>().HasMaxLength(20);
            e.HasOne(m => m.InventoryItem)
             .WithMany(i => i.Movements)
             .HasForeignKey(m => m.InventoryItemId)
             .OnDelete(DeleteBehavior.Restrict);
            // Trazabilidad del despacho; un pedido nunca se borra físicamente
            e.HasOne<Order>()
             .WithMany()
             .HasForeignKey(m => m.OrderId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Order>(e =>
        {
            e.HasIndex(o => new { o.TenantId, o.OrderNumber }).IsUnique();
            // Índices para los listados del lado de lectura (filtro por estado, orden por fecha)
            e.HasIndex(o => new { o.TenantId, o.Status });
            e.HasIndex(o => new { o.TenantId, o.CreatedAt });
            e.HasIndex(o => new { o.ChangedAt, o.Id });
            e.Property(o => o.OrderNumber).HasMaxLength(32).IsRequired();
            e.Property(o => o.CustomerName).HasMaxLength(200).IsRequired();
            e.Property(o => o.CustomerEmail).HasMaxLength(320);
            e.Property(o => o.CancellationReason).HasMaxLength(500);
            e.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(o => o.Total).HasPrecision(18, 2);
            e.HasOne(o => o.CreatedBy)
             .WithMany()
             .HasForeignKey(o => o.CreatedByUserId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderItem>(e =>
        {
            e.Property(oi => oi.Sku).HasMaxLength(64).IsRequired();
            e.Property(oi => oi.ProductName).HasMaxLength(200).IsRequired();
            e.Property(oi => oi.UnitPrice).HasPrecision(18, 2);
            e.HasOne(oi => oi.Order)
             .WithMany(o => o.Items)
             .HasForeignKey(oi => oi.OrderId);
            e.HasOne(oi => oi.Product)
             .WithMany()
             .HasForeignKey(oi => oi.ProductId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ---- Modelos de lectura (vistas SQL, creadas en migraciones) ----

        modelBuilder.Entity<OrderDailyStat>(e =>
        {
            e.HasNoKey();
            e.ToView("OrderDailyStats");
            e.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(s => s.TotalAmount).HasPrecision(18, 2);
        });

        // ---- Global query filters: tenant + soft delete ----
        // Se aplica dinámicamente a toda entidad ITenantScoped,
        // así no se olvida ninguna al agregar entidades futuras.

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(ITenantScoped).IsAssignableFrom(entityType.ClrType))
            {
                // Entidades: tenant + soft delete. Modelos de lectura (sin BaseEntity): solo
                // tenant, porque la vista ya excluye las filas eliminadas.
                var filter = typeof(BaseEntity).IsAssignableFrom(entityType.ClrType)
                    ? nameof(SetTenantFilter)
                    : nameof(SetTenantOnlyFilter);

                var method = typeof(AppDbContext)
                    .GetMethod(filter,
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
                    .MakeGenericMethod(entityType.ClrType);

                method.Invoke(this, new object[] { modelBuilder });
            }
            else if (typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
            {
                // Entidades sin tenant (ej. Tenant mismo): solo soft delete
                var method = typeof(AppDbContext)
                    .GetMethod(nameof(SetSoftDeleteFilter),
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
                    .MakeGenericMethod(entityType.ClrType);

                method.Invoke(this, new object[] { modelBuilder });
            }
        }
    }

    private void SetTenantFilter<T>(ModelBuilder modelBuilder)
        where T : BaseEntity, ITenantScoped
    {
        modelBuilder.Entity<T>().HasQueryFilter(e =>
            !e.IsDeleted &&
            _tenantProvider.TenantId != null &&
            e.TenantId == _tenantProvider.TenantId);
    }

    private void SetTenantOnlyFilter<T>(ModelBuilder modelBuilder)
        where T : class, ITenantScoped
    {
        modelBuilder.Entity<T>().HasQueryFilter(e =>
            _tenantProvider.TenantId != null &&
            e.TenantId == _tenantProvider.TenantId);
    }

    private void SetSoftDeleteFilter<T>(ModelBuilder modelBuilder)
        where T : BaseEntity
    {
        modelBuilder.Entity<T>().HasQueryFilter(e => !e.IsDeleted);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyAuditAndTenantRules();

        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // xmin cambió entre la lectura y el guardado: otra petición modificó la fila
            throw new ConflictException(
                "El registro fue modificado por otra operación al mismo tiempo. Recarga los datos e intenta de nuevo.", ex);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation
        })
        {
            // Red de seguridad: dos peticiones simultáneas pasaron la validación previa de
            // unicidad; el índice único de la base de datos rechaza a la segunda.
            throw new ConflictException("Ya existe un registro con esos datos únicos.", ex);
        }
    }

    private void ApplyAuditAndTenantRules()
    {
        var tenantId = _tenantProvider.TenantId;
        // Un mismo instante para todo el SaveChanges: el agregado cambia junto
        var now = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    // Asignación automática de tenant en inserts
                    if (entry.Entity is ITenantScoped scoped &&
                        scoped.TenantId == Guid.Empty &&
                        tenantId.HasValue)
                    {
                        scoped.TenantId = tenantId.Value;
                    }
                    entry.Entity.ChangedAt = now;
                    break;

                case EntityState.Modified:
                    entry.Entity.UpdatedAt = now;
                    entry.Entity.ChangedAt = now;
                    break;

                case EntityState.Deleted:
                    // Soft delete: convertir deletes físicos en lógicos
                    entry.State = EntityState.Modified;
                    entry.Entity.IsDeleted = true;
                    entry.Entity.UpdatedAt = now;
                    entry.Entity.ChangedAt = now;
                    break;
            }
        }
    }
}
