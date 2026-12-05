using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Common.Interfaces;
using OrderFlow.Application.Features.Analytics.Common;
using OrderFlow.Domain.Entities;

namespace OrderFlow.Application.Features.Analytics.GetSalesByPeriod;

public class GetSalesByPeriodQueryHandler : IRequestHandler<GetSalesByPeriodQuery, SalesReportDto>
{
    private static readonly OrderStatus[] SaleStatuses = Order.SaleStatuses;

    private readonly IReportingDbContext _db;
    private readonly TimeProvider _clock;

    public GetSalesByPeriodQueryHandler(IReportingDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<SalesReportDto> Handle(GetSalesByPeriodQuery request, CancellationToken cancellationToken)
    {
        var range = ReportRange.Resolve(request, _clock);
        var previous = range.Previous();

        // Una sola consulta cubre el rango y el anterior: ventas agregadas por día
        var daily = await _db.FactOrders
            .Where(o => o.CreatedDateKey >= previous.FromKey && o.CreatedDateKey <= range.ToKey &&
                        SaleStatuses.Contains(o.Status))
            .GroupBy(o => o.CreatedDateKey)
            .Select(g => new DailySales(g.Key, g.Sum(o => o.Total), g.Count(), g.Sum(o => o.Units)))
            .ToListAsync(cancellationToken);

        var calendar = await ReportCalendar.LoadAsync(_db, range, request.Granularity, cancellationToken);
        var inRange = daily.Where(d => d.DateKey >= range.FromKey).ToList();
        var byPeriod = inRange.ToLookup(d => calendar.PeriodOf(d.DateKey));

        var periods = calendar.Periods
            .Select(start =>
            {
                var totals = Sum(byPeriod[start]);
                return new SalesPeriodDto(start, totals.Revenue, totals.Orders, totals.Units, totals.AverageTicket);
            })
            .ToList();

        return new SalesReportDto(
            range.From, range.To, request.Granularity, periods, Sum(inRange),
            previous.From, previous.To, Sum(daily.Where(d => d.DateKey < range.FromKey)));
    }

    private static SalesTotalsDto Sum(IEnumerable<DailySales> days)
    {
        decimal revenue = 0;
        int orders = 0, units = 0;
        foreach (var day in days)
        {
            revenue += day.Revenue;
            orders += day.Orders;
            units += day.Units;
        }

        return new SalesTotalsDto(revenue, orders, units, orders == 0 ? 0 : Statistics.Round(revenue / orders));
    }

    private sealed record DailySales(int DateKey, decimal Revenue, int Orders, int Units);
}
