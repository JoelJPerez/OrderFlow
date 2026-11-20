using FluentValidation;
using MediatR;
using OrderFlow.Application.Common.Models;
using OrderFlow.Application.Features.Orders.Common;
using OrderFlow.Domain.Entities;

namespace OrderFlow.Application.Features.Orders.GetOrders;

/// <summary>
/// Listado paginado de pedidos. From/To son fechas (UTC) inclusivas sobre CreatedAt.
/// </summary>
public record GetOrdersQuery(
    OrderStatus? Status = null,
    string? Search = null,
    DateOnly? From = null,
    DateOnly? To = null,
    int Page = 1,
    int PageSize = 20) : IRequest<PagedResult<OrderSummaryDto>>;

public class GetOrdersQueryValidator : AbstractValidator<GetOrdersQuery>
{
    public GetOrdersQueryValidator()
    {
        this.AddPagingRules(x => x.Page, x => x.PageSize);
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Search).MaximumLength(100);
        RuleFor(x => x.To)
            .GreaterThanOrEqualTo(x => x.From)
            .When(x => x.From.HasValue && x.To.HasValue)
            .WithMessage("La fecha final debe ser igual o posterior a la inicial.");
    }
}
