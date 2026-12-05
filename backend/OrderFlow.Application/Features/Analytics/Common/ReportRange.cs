using FluentValidation;
using OrderFlow.Application.Common.ReadModels.Reporting;

namespace OrderFlow.Application.Features.Analytics.Common;

/// <summary>Agrupación temporal de las series.</summary>
public enum Granularity
{
    Day,
    Week,
    Month
}

/// <summary>Consultas de analítica sobre un rango de días UTC inclusivo.</summary>
public interface IReportRangeQuery
{
    DateOnly? From { get; }
    DateOnly? To { get; }
}

/// <summary>
/// Rango de días UTC inclusivo. Sin fechas, los últimos 90 días hasta hoy; con una sola,
/// la otra se completa desde ella.
/// </summary>
public readonly record struct ReportRange(DateOnly From, DateOnly To)
{
    public const int DefaultDays = 90;
    public const int MaxDays = 731;

    // Límites de rpt.DimDate
    public static readonly DateOnly MinDate = new(2000, 1, 1);
    public static readonly DateOnly MaxDate = new(2099, 12, 31);

    public int Days => To.DayNumber - From.DayNumber + 1;
    public int FromKey => DimDate.KeyOf(From);
    public int ToKey => DimDate.KeyOf(To);

    /// <summary>DimDate.DayNumber del primer y del último día.</summary>
    public int FromDayNumber => From.DayNumber - MinDate.DayNumber;
    public int ToDayNumber => To.DayNumber - MinDate.DayNumber;

    /// <summary>El rango del mismo largo inmediatamente anterior.</summary>
    public ReportRange Previous() => new(From.AddDays(-Days), From.AddDays(-1));

    public static ReportRange Resolve(IReportRangeQuery query, TimeProvider clock)
    {
        var to = query.To ?? (query.From is { } from && from.AddDays(DefaultDays - 1) < Today(clock)
            ? from.AddDays(DefaultDays - 1)
            : Today(clock));
        return new ReportRange(query.From ?? to.AddDays(-(DefaultDays - 1)), to);
    }

    private static DateOnly Today(TimeProvider clock) => DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
}

public static class ReportRangeRules
{
    /// <summary>Valida el rango ya resuelto, con los mismos defaults que usará el handler.</summary>
    public static void AddReportRangeRules<T>(this AbstractValidator<T> validator, TimeProvider clock)
        where T : IReportRangeQuery
    {
        validator.RuleFor(x => x).Custom((query, context) =>
        {
            var range = ReportRange.Resolve(query, clock);

            if (range.From < ReportRange.MinDate || range.To > ReportRange.MaxDate)
                context.AddFailure(nameof(IReportRangeQuery.From), "Las fechas deben estar entre los años 2000 y 2099.");
            else if (range.To < range.From)
                context.AddFailure(nameof(IReportRangeQuery.To), "La fecha final debe ser igual o posterior a la inicial.");
            else if (range.Days > ReportRange.MaxDays)
                context.AddFailure(nameof(IReportRangeQuery.From), "El rango no puede superar los 2 años (731 días).");
        });
    }
}
