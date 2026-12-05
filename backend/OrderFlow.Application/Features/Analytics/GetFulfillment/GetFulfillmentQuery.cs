using FluentValidation;
using MediatR;
using OrderFlow.Application.Features.Analytics.Common;

namespace OrderFlow.Application.Features.Analytics.GetFulfillment;

/// <summary>
/// Tiempos de fulfillment de los pedidos entregados en el rango (cohorte por día UTC de
/// entrega): promedio por etapa, P50/P90 del lead time, serie por período y distribución.
/// </summary>
public record GetFulfillmentQuery(
    DateOnly? From = null,
    DateOnly? To = null,
    Granularity Granularity = Granularity.Week) : IRequest<FulfillmentReportDto>, IReportRangeQuery;

public class GetFulfillmentQueryValidator : AbstractValidator<GetFulfillmentQuery>
{
    public GetFulfillmentQueryValidator(TimeProvider clock)
    {
        this.AddReportRangeRules(clock);
        RuleFor(x => x.Granularity).IsInEnum();
    }
}

/// <summary>Horas promedio de cada etapa: creación → confirmación → despacho → entrega.</summary>
public record FulfillmentStagesDto(
    double? HoursToConfirm, double? HoursToShip, double? HoursInTransit, double? LeadTimeHours);

public record FulfillmentReportDto(
    DateOnly From,
    DateOnly To,
    Granularity Granularity,
    int DeliveredOrders,
    FulfillmentStagesDto Averages,
    double? P50LeadTimeHours,
    double? P90LeadTimeHours,
    IReadOnlyList<FulfillmentPeriodDto> Periods,
    IReadOnlyList<LeadTimeBucketDto> Distribution);

public record FulfillmentPeriodDto(DateOnly PeriodStart, int DeliveredOrders, FulfillmentStagesDto Averages);

/// <param name="MaxHours">Límite superior exclusivo; null en el último tramo.</param>
public record LeadTimeBucketDto(string Label, double MinHours, double? MaxHours, int Orders);
