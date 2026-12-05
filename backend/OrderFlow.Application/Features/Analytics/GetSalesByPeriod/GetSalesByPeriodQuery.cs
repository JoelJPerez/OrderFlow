using FluentValidation;
using MediatR;
using OrderFlow.Application.Features.Analytics.Common;

namespace OrderFlow.Application.Features.Analytics.GetSalesByPeriod;

/// <summary>
/// Ventas por período (pedidos confirmados, despachados o entregados, por día UTC de
/// creación), con los totales del rango y del rango anterior del mismo largo.
/// </summary>
public record GetSalesByPeriodQuery(
    DateOnly? From = null,
    DateOnly? To = null,
    Granularity Granularity = Granularity.Day) : IRequest<SalesReportDto>, IReportRangeQuery;

public class GetSalesByPeriodQueryValidator : AbstractValidator<GetSalesByPeriodQuery>
{
    public GetSalesByPeriodQueryValidator(TimeProvider clock)
    {
        this.AddReportRangeRules(clock);
        RuleFor(x => x.Granularity).IsInEnum();
    }
}

public record SalesReportDto(
    DateOnly From,
    DateOnly To,
    Granularity Granularity,
    IReadOnlyList<SalesPeriodDto> Periods,
    SalesTotalsDto Totals,
    DateOnly PreviousFrom,
    DateOnly PreviousTo,
    SalesTotalsDto PreviousTotals);

public record SalesPeriodDto(DateOnly PeriodStart, decimal Revenue, int Orders, int Units, decimal AverageTicket);

public record SalesTotalsDto(decimal Revenue, int Orders, int Units, decimal AverageTicket);
