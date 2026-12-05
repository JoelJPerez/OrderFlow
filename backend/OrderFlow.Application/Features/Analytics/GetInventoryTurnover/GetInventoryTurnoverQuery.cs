using FluentValidation;
using MediatR;
using OrderFlow.Application.Features.Analytics.Common;

namespace OrderFlow.Application.Features.Analytics.GetInventoryTurnover;

/// <summary>
/// Rotación de inventario por producto, calculada desde el kardex: unidades despachadas
/// sobre el stock promedio exacto del rango (no un promedio de inicio y fin).
/// </summary>
public record GetInventoryTurnoverQuery(DateOnly? From = null, DateOnly? To = null)
    : IRequest<InventoryTurnoverReportDto>, IReportRangeQuery;

public class GetInventoryTurnoverQueryValidator : AbstractValidator<GetInventoryTurnoverQuery>
{
    public GetInventoryTurnoverQueryValidator(TimeProvider clock)
    {
        this.AddReportRangeRules(clock);
    }
}

public record InventoryTurnoverReportDto(
    DateOnly From,
    DateOnly To,
    int Days,
    int UnitsShipped,
    double AverageOnHand,
    double? Turnover,
    IReadOnlyList<InventoryTurnoverDto> Items);

/// <param name="Turnover">Veces que rotó el stock promedio en el rango; null sin stock.</param>
/// <param name="DaysOfCover">Días que dura el stock al cierre al ritmo de despacho del rango; null sin despachos.</param>
public record InventoryTurnoverDto(
    Guid ProductId,
    string Sku,
    string Name,
    int UnitsShipped,
    double AverageOnHand,
    double? Turnover,
    int ClosingStock,
    double? DaysOfCover);
