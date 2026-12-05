using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Common.Interfaces;

namespace OrderFlow.Application.Features.Analytics.Common;

/// <summary>
/// Días del rango con su período según DimDate. Los hechos se agregan por día en SQL Server
/// y aquí se suben a semana o mes: así la serie trae todos los períodos, también los vacíos,
/// y el GROUP BY nunca depende de un parámetro. Las semanas empiezan el lunes; el primer y
/// el último período pueden quedar parciales.
/// </summary>
public sealed class ReportCalendar
{
    private readonly Dictionary<int, DateOnly> _periodOfDay;

    private ReportCalendar(Dictionary<int, DateOnly> periodOfDay)
    {
        _periodOfDay = periodOfDay;
        Periods = periodOfDay.Values.Distinct().Order().ToList();
    }

    /// <summary>Inicio de cada período del rango, en orden.</summary>
    public IReadOnlyList<DateOnly> Periods { get; }

    public DateOnly PeriodOf(int dateKey) => _periodOfDay[dateKey];

    public static async Task<ReportCalendar> LoadAsync(
        IReportingDbContext db, ReportRange range, Granularity granularity, CancellationToken cancellationToken)
    {
        var days = await db.DimDates
            .Where(d => d.DateKey >= range.FromKey && d.DateKey <= range.ToKey)
            .Select(d => new { d.DateKey, d.Date, d.WeekStart, d.MonthStart })
            .ToListAsync(cancellationToken);

        return new ReportCalendar(days.ToDictionary(d => d.DateKey, d => granularity switch
        {
            Granularity.Week => d.WeekStart,
            Granularity.Month => d.MonthStart,
            _ => d.Date
        }));
    }
}
