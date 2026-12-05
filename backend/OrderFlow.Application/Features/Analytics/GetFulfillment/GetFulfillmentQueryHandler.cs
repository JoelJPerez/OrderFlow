using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Common.Interfaces;
using OrderFlow.Application.Features.Analytics.Common;

namespace OrderFlow.Application.Features.Analytics.GetFulfillment;

/// <summary>
/// Las duraciones son columnas calculadas de FactOrder; aquí solo se leen las de la cohorte
/// (una fila liviana por pedido entregado) y se resumen en memoria, porque los percentiles
/// necesitan los valores ordenados.
/// </summary>
public class GetFulfillmentQueryHandler : IRequestHandler<GetFulfillmentQuery, FulfillmentReportDto>
{
    private static readonly (string Label, double Min, double? Max)[] Buckets =
    [
        ("< 1 día", 0, 24),
        ("1–2 días", 24, 48),
        ("2–3 días", 48, 72),
        ("3–5 días", 72, 120),
        ("5–7 días", 120, 168),
        ("> 7 días", 168, null)
    ];

    private readonly IReportingDbContext _db;
    private readonly TimeProvider _clock;

    public GetFulfillmentQueryHandler(IReportingDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<FulfillmentReportDto> Handle(GetFulfillmentQuery request, CancellationToken cancellationToken)
    {
        var range = ReportRange.Resolve(request, _clock);

        var delivered = await _db.FactOrders
            .Where(o => o.DeliveredDateKey >= range.FromKey && o.DeliveredDateKey <= range.ToKey)
            .Select(o => new Delivered(
                o.DeliveredDateKey!.Value,
                o.HoursToConfirm ?? 0,
                o.HoursToShip ?? 0,
                o.HoursInTransit ?? 0,
                o.LeadTimeHours ?? 0))
            .ToListAsync(cancellationToken);

        var calendar = await ReportCalendar.LoadAsync(_db, range, request.Granularity, cancellationToken);
        var byPeriod = delivered.ToLookup(d => calendar.PeriodOf(d.DateKey));
        var leadTimes = delivered.Select(d => d.LeadTime).Order().ToList();

        return new FulfillmentReportDto(
            range.From,
            range.To,
            request.Granularity,
            delivered.Count,
            Averages(delivered),
            Statistics.Percentile(leadTimes, 0.5),
            Statistics.Percentile(leadTimes, 0.9),
            calendar.Periods
                .Select(start => new FulfillmentPeriodDto(start, byPeriod[start].Count(), Averages(byPeriod[start].ToList())))
                .ToList(),
            Buckets
                .Select(b => new LeadTimeBucketDto(b.Label, b.Min, b.Max,
                    leadTimes.Count(h => h >= b.Min && (b.Max is null || h < b.Max))))
                .ToList());
    }

    private static FulfillmentStagesDto Averages(IReadOnlyCollection<Delivered> orders) => new(
        Statistics.Average(orders.Select(o => o.ToConfirm).ToList()),
        Statistics.Average(orders.Select(o => o.ToShip).ToList()),
        Statistics.Average(orders.Select(o => o.InTransit).ToList()),
        Statistics.Average(orders.Select(o => o.LeadTime).ToList()));

    private sealed record Delivered(int DateKey, double ToConfirm, double ToShip, double InTransit, double LeadTime);
}
