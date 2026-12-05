using OrderFlow.Domain.Entities;

namespace OrderFlow.Application.Features.Dashboard.GetDashboard;

public record DashboardDto(
    SalesSummaryDto CurrentMonth,
    SalesSummaryDto PreviousMonth,
    IReadOnlyList<OrderStatusStatDto> OrdersByStatus,
    IReadOnlyList<DailySalesDto> DailySales,
    int LowStockCount,
    IReadOnlyList<LowStockProductDto> LowStockProducts);

/// <summary>Ventas de un mes calendario (UTC). MonthStart es el día 1 del mes.</summary>
public record SalesSummaryDto(
    DateOnly MonthStart,
    decimal Amount,
    int OrderCount,
    decimal AverageOrderValue);

public record OrderStatusStatDto(
    OrderStatus Status,
    int OrderCount,
    decimal TotalAmount);

public record DailySalesDto(
    DateOnly Day,
    decimal Amount,
    int OrderCount);

public record LowStockProductDto(
    Guid Id,
    string Sku,
    string Name,
    int QuantityOnHand,
    int QuantityReserved,
    int QuantityAvailable,
    int ReorderPoint);
