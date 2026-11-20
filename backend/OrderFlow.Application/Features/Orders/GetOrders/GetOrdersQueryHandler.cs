using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Common.Interfaces;
using OrderFlow.Application.Common.Models;
using OrderFlow.Application.Features.Orders.Common;

namespace OrderFlow.Application.Features.Orders.GetOrders;

public class GetOrdersQueryHandler
    : IRequestHandler<GetOrdersQuery, PagedResult<OrderSummaryDto>>
{
    private readonly IAppDbContext _db;

    public GetOrdersQueryHandler(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<OrderSummaryDto>> Handle(
        GetOrdersQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Orders.AsNoTracking();

        if (request.Status is { } status)
            query = query.Where(o => o.Status == status);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = $"%{request.Search.Trim()}%";
            query = query.Where(o =>
                EF.Functions.ILike(o.OrderNumber, term) ||
                EF.Functions.ILike(o.CustomerName, term));
        }

        // Rango de fechas cerrado-abierto en UTC: [From 00:00, To+1 00:00)
        if (request.From is { } from)
        {
            var fromUtc = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(o => o.CreatedAt >= fromUtc);
        }

        if (request.To is { } to)
        {
            var toUtcExclusive = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(o => o.CreatedAt < toUtcExclusive);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(o => o.CreatedAt)
            .ThenByDescending(o => o.OrderNumber)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(o => new OrderSummaryDto(
                o.Id, o.OrderNumber, o.CustomerName, o.Status,
                o.Total, o.Items.Count, o.CreatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<OrderSummaryDto>(items, totalCount, request.Page, request.PageSize);
    }
}
