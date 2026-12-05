using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using OrderFlow.Application.Common.ReadModels;
using OrderFlow.Domain.Entities;

namespace OrderFlow.Application.Common.Interfaces;

public interface IAppDbContext
{
    DbSet<Tenant> Tenants { get; }
    DbSet<User> Users { get; }
    DbSet<Product> Products { get; }
    DbSet<InventoryItem> InventoryItems { get; }

    /// <summary>Kardex: movimientos físicos de inventario (solo inserción).</summary>
    DbSet<InventoryMovement> InventoryMovements { get; }
    DbSet<Order> Orders { get; }
    DbSet<OrderItem> OrderItems { get; }

    /// <summary>Modelo de lectura del dashboard (vista SQL, solo consulta).</summary>
    DbSet<OrderDailyStat> OrderDailyStats { get; }

    /// <summary>Acceso a transacciones explícitas (ver TransactionBehavior).</summary>
    DatabaseFacade Database { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
