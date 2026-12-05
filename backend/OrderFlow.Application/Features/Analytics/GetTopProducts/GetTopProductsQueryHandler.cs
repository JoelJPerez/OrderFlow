using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Common.Interfaces;
using OrderFlow.Application.Features.Analytics.Common;
using OrderFlow.Domain.Entities;

namespace OrderFlow.Application.Features.Analytics.GetTopProducts;

public class GetTopProductsQueryHandler : IRequestHandler<GetTopProductsQuery, TopProductsReportDto>
{
    private static readonly OrderStatus[] SaleStatuses = Order.SaleStatuses;

    private readonly IReportingDbContext _db;
    private readonly TimeProvider _clock;

    public GetTopProductsQueryHandler(IReportingDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<TopProductsReportDto> Handle(GetTopProductsQuery request, CancellationToken cancellationToken)
    {
        var range = ReportRange.Resolve(request, _clock);

        // Líneas de los pedidos que cuentan como venta en el rango
        var lines =
            from line in _db.FactOrderLines
            join order in _db.FactOrders
                on new { line.TenantId, line.OrderId } equals new { order.TenantId, order.OrderId }
            where order.CreatedDateKey >= range.FromKey && order.CreatedDateKey <= range.ToKey &&
                  SaleStatuses.Contains(order.Status)
            select line;

        var totals = await lines
            .GroupBy(_ => 1)
            .Select(g => new { Revenue = g.Sum(l => l.LineTotal), Units = g.Sum(l => l.Quantity) })
            .FirstOrDefaultAsync(cancellationToken);

        // Un producto aparece una sola vez por pedido (regla del dominio): líneas = pedidos
        var byProduct = lines
            .GroupBy(l => l.ProductId)
            .Select(g => new
            {
                ProductId = g.Key,
                Units = g.Sum(l => l.Quantity),
                Revenue = g.Sum(l => l.LineTotal),
                Orders = g.Count(),
                Sku = g.Max(l => l.Sku),
                Name = g.Max(l => l.ProductName)
            });

        var top = await (request.SortBy == TopProductsSort.Units
                ? byProduct.OrderByDescending(p => p.Units).ThenByDescending(p => p.Revenue)
                : byProduct.OrderByDescending(p => p.Revenue).ThenByDescending(p => p.Units))
            .ThenBy(p => p.ProductId)
            .Take(request.Limit)
            .ToListAsync(cancellationToken);

        // Nombre actual desde la dimensión; si el producto no llegó aún, el snapshot de la venta
        var ids = top.Select(p => p.ProductId).ToList();
        var current = await _db.DimProducts
            .Where(p => ids.Contains(p.ProductId))
            .ToDictionaryAsync(p => p.ProductId, p => new { p.Sku, p.Name }, cancellationToken);

        var totalRevenue = totals?.Revenue ?? 0;
        var items = top
            .Select(p => new TopProductDto(
                p.ProductId,
                current.GetValueOrDefault(p.ProductId)?.Sku ?? p.Sku,
                current.GetValueOrDefault(p.ProductId)?.Name ?? p.Name,
                p.Units,
                p.Revenue,
                p.Orders,
                totalRevenue == 0 ? 0 : Statistics.Round(p.Revenue * 100 / totalRevenue)))
            .ToList();

        return new TopProductsReportDto(range.From, range.To, request.SortBy, totalRevenue, totals?.Units ?? 0, items);
    }
}
