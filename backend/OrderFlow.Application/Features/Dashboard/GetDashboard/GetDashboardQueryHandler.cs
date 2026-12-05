using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Common.Interfaces;
using OrderFlow.Application.Features.Products.Common;
using OrderFlow.Domain.Entities;

namespace OrderFlow.Application.Features.Dashboard.GetDashboard;

/// <summary>
/// Lado de lectura del CQRS: los pedidos se agregan en la base sobre la vista OrderDailyStats
/// (ya agrupada por día y estado), sin materializar entidades. Son cuatro consultas pequeñas
/// que usan los índices por tenant existentes.
/// </summary>
public class GetDashboardQueryHandler : IRequestHandler<GetDashboardQuery, DashboardDto>
{
    public const int DailySalesDays = 30;
    public const int LowStockListSize = 10;

    // Un pedido cuenta como venta desde que se confirma: un borrador todavía puede
    // cambiar y uno cancelado no se cobra.
    private static readonly OrderStatus[] SaleStatuses =
        [OrderStatus.Confirmed, OrderStatus.Shipped, OrderStatus.Delivered];

    private readonly IAppDbContext _db;
    private readonly TimeProvider _clock;

    public GetDashboardQueryHandler(IAppDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<DashboardDto> Handle(GetDashboardQuery request, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(_clock.GetUtcNow().UtcDateTime);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var previousMonthStart = monthStart.AddMonths(-1);
        var dailyFrom = today.AddDays(-(DailySalesDays - 1));
        var salesFrom = dailyFrom < previousMonthStart ? dailyFrom : previousMonthStart;

        // 1) Pedidos por estado (histórico completo)
        var byStatus = await _db.OrderDailyStats
            .GroupBy(s => s.Status)
            .Select(g => new
            {
                Status = g.Key,
                OrderCount = g.Sum(s => s.OrderCount),
                TotalAmount = g.Sum(s => s.TotalAmount)
            })
            .ToDictionaryAsync(s => s.Status, cancellationToken);

        // 2) Ventas por día desde el inicio del mes anterior (o de la ventana de 30 días)
        var salesByDay = await _db.OrderDailyStats
            .Where(s => s.Day >= salesFrom && SaleStatuses.Contains(s.Status))
            .GroupBy(s => s.Day)
            .Select(g => new DailySalesDto(
                g.Key,
                g.Sum(s => s.TotalAmount),
                g.Sum(s => s.OrderCount)))
            .ToDictionaryAsync(s => s.Day, cancellationToken);

        // 3) y 4) Stock bajo: productos activos con lo disponible en o bajo su punto de
        // reorden. Primero los más críticos (mayor faltante respecto al punto de reorden).
        var lowStock = _db.Products
            .AsNoTracking()
            .Where(p => p.IsActive)
            .Where(ProductProjections.IsLowStock);

        var lowStockCount = await lowStock.CountAsync(cancellationToken);

        var lowStockProducts = await lowStock
            .OrderBy(p => p.Inventory!.QuantityOnHand - p.Inventory.QuantityReserved - p.Inventory.ReorderPoint)
            .ThenBy(p => p.Name)
            .Take(LowStockListSize)
            .Select(p => new LowStockProductDto(
                p.Id, p.Sku, p.Name,
                p.Inventory!.QuantityOnHand,
                p.Inventory.QuantityReserved,
                p.Inventory.QuantityOnHand - p.Inventory.QuantityReserved,
                p.Inventory.ReorderPoint))
            .ToListAsync(cancellationToken);

        // Los estados sin pedidos y los días sin ventas aparecen en cero: el cliente
        // recibe series completas y no tiene que rellenar huecos.
        var ordersByStatus = Enum.GetValues<OrderStatus>()
            .Select(status => byStatus.TryGetValue(status, out var s)
                ? new OrderStatusStatDto(status, s.OrderCount, s.TotalAmount)
                : new OrderStatusStatDto(status, 0, 0m))
            .ToList();

        var dailySales = Enumerable.Range(0, DailySalesDays)
            .Select(offset => dailyFrom.AddDays(offset))
            .Select(day => salesByDay.TryGetValue(day, out var s) ? s : new DailySalesDto(day, 0m, 0))
            .ToList();

        return new DashboardDto(
            Summarize(salesByDay.Values, monthStart),
            Summarize(salesByDay.Values, previousMonthStart),
            ordersByStatus,
            dailySales,
            lowStockCount,
            lowStockProducts);
    }

    private static SalesSummaryDto Summarize(IEnumerable<DailySalesDto> days, DateOnly monthStart)
    {
        var nextMonthStart = monthStart.AddMonths(1);
        var inMonth = days.Where(d => d.Day >= monthStart && d.Day < nextMonthStart).ToList();

        var amount = inMonth.Sum(d => d.Amount);
        var orderCount = inMonth.Sum(d => d.OrderCount);
        var average = orderCount == 0 ? 0m : Math.Round(amount / orderCount, 2);

        return new SalesSummaryDto(monthStart, amount, orderCount, average);
    }
}
