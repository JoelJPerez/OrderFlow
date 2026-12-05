using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Common.Interfaces;
using OrderFlow.Application.Features.Analytics.Common;
using OrderFlow.Domain.Entities;

namespace OrderFlow.Application.Features.Analytics.GetInventoryTurnover;

/// <summary>
/// Stock promedio exacto sin tabla de snapshots. Con S0 el saldo al inicio del rango, cada
/// movimiento del día d suma su cantidad a todos los días desde d hasta el cierre T, así que:
/// <code>promedio = (S0 × N + Σ cambio × (T − d + 1)) / N</code>
/// donde N son los días del rango en que el producto existió. Es una sola consulta agregada
/// por producto sobre FactInventoryMovement, con el día de cada movimiento desde DimDate.
/// </summary>
public class GetInventoryTurnoverQueryHandler : IRequestHandler<GetInventoryTurnoverQuery, InventoryTurnoverReportDto>
{
    private readonly IReportingDbContext _db;
    private readonly TimeProvider _clock;

    public GetInventoryTurnoverQueryHandler(IReportingDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<InventoryTurnoverReportDto> Handle(
        GetInventoryTurnoverQuery request, CancellationToken cancellationToken)
    {
        var range = ReportRange.Resolve(request, _clock);
        var fromDay = range.FromDayNumber;
        var toDay = range.ToDayNumber;

        var ledger = await (
                from m in _db.FactInventoryMovements
                join d in _db.DimDates on m.OccurredDateKey equals d.DateKey
                where m.OccurredDateKey <= range.ToKey
                group new { m.Type, m.QuantityChange, d.DayNumber } by m.ProductId
                into g
                select new
                {
                    ProductId = g.Key,
                    Opening = g.Sum(x => x.DayNumber < fromDay ? x.QuantityChange : 0),
                    InRange = g.Sum(x => x.DayNumber >= fromDay ? x.QuantityChange : 0),
                    Weighted = g.Sum(x => x.DayNumber >= fromDay ? (long)x.QuantityChange * (toDay - x.DayNumber + 1) : 0L),
                    Shipped = g.Sum(x => x.DayNumber >= fromDay && x.Type == InventoryMovementType.Shipment
                        ? -x.QuantityChange
                        : 0),
                    FirstDay = g.Min(x => x.DayNumber)
                })
            .ToListAsync(cancellationToken);

        var ids = ledger.Select(p => p.ProductId).ToList();
        var products = await _db.DimProducts
            .Where(p => ids.Contains(p.ProductId))
            .ToDictionaryAsync(p => p.ProductId, p => new { p.Sku, p.Name }, cancellationToken);

        var items = ledger
            .Select(p =>
            {
                var days = toDay - Math.Max(fromDay, p.FirstDay) + 1;
                var average = (p.Opening * (double)days + p.Weighted) / days;
                var closing = p.Opening + p.InRange;
                var product = products.GetValueOrDefault(p.ProductId);

                return new InventoryTurnoverDto(
                    p.ProductId,
                    product?.Sku ?? "—",
                    product?.Name ?? "Producto no sincronizado",
                    p.Shipped,
                    Statistics.Round(average),
                    average > 0 ? Statistics.Round(p.Shipped / average) : null,
                    closing,
                    p.Shipped > 0 ? Statistics.Round(closing / ((double)p.Shipped / days)) : null);
            })
            .OrderByDescending(p => p.Turnover ?? -1)
            .ThenByDescending(p => p.UnitsShipped)
            .ThenBy(p => p.Sku)
            .ToList();

        var shipped = items.Sum(p => p.UnitsShipped);
        var averageOnHand = Statistics.Round(items.Sum(p => p.AverageOnHand));

        return new InventoryTurnoverReportDto(
            range.From, range.To, range.Days, shipped, averageOnHand,
            averageOnHand > 0 ? Statistics.Round(shipped / averageOnHand) : null,
            items);
    }
}
