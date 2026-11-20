using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Common.Interfaces;
using OrderFlow.Domain.Entities;

namespace OrderFlow.Application.Features.Orders.Common;

/// <summary>
/// Proyección de lectura del detalle de un pedido. La usan la query GetOrderById y los
/// comandos (para devolver el estado final), así ambos lados responden con el mismo DTO.
/// </summary>
public static class OrderReadQueries
{
    public static async Task<OrderDto?> FindOrderDtoAsync(
        this IAppDbContext db, Guid orderId, CancellationToken cancellationToken)
    {
        var row = await db.Orders
            .AsNoTracking()
            .Where(o => o.Id == orderId)
            .Select(o => new
            {
                o.Id,
                o.OrderNumber,
                o.CustomerName,
                o.CustomerEmail,
                o.Status,
                o.Total,
                o.CreatedAt,
                o.ConfirmedAt,
                o.ShippedAt,
                o.DeliveredAt,
                o.CancelledAt,
                o.CancellationReason,
                o.CreatedByUserId,
                // Subconsulta en vez de navegar a CreatedBy: si el usuario llegara a
                // eliminarse (soft delete), el pedido sigue apareciendo con nombre null.
                CreatedByName = db.Users
                    .Where(u => u.Id == o.CreatedByUserId)
                    .Select(u => u.FullName)
                    .FirstOrDefault(),
                // Las líneas usan sus snapshots, no el producto actual
                Items = o.Items
                    .OrderBy(i => i.Sku)
                    .Select(i => new { i.ProductId, i.Sku, i.ProductName, i.Quantity, i.UnitPrice })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (row is null) return null;

        // LineTotal se calcula en memoria para conservar la escala del precio (2 decimales)
        var items = row.Items
            .Select(i => new OrderItemDto(
                i.ProductId, i.Sku, i.ProductName, i.Quantity, i.UnitPrice, i.Quantity * i.UnitPrice))
            .ToList();

        return new OrderDto(
            row.Id, row.OrderNumber, row.CustomerName, row.CustomerEmail,
            row.Status, row.Total, row.CreatedAt,
            row.ConfirmedAt, row.ShippedAt, row.DeliveredAt, row.CancelledAt,
            row.CancellationReason, row.CreatedByUserId, row.CreatedByName,
            items, Order.AllowedTransitionsFrom(row.Status));
    }
}
