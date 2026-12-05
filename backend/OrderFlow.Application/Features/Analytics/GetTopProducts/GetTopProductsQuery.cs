using FluentValidation;
using MediatR;
using OrderFlow.Application.Features.Analytics.Common;

namespace OrderFlow.Application.Features.Analytics.GetTopProducts;

public enum TopProductsSort
{
    Revenue,
    Units
}

/// <summary>Productos más vendidos del rango, por ingresos o por unidades.</summary>
public record GetTopProductsQuery(
    DateOnly? From = null,
    DateOnly? To = null,
    int Limit = 10,
    TopProductsSort SortBy = TopProductsSort.Revenue) : IRequest<TopProductsReportDto>, IReportRangeQuery;

public class GetTopProductsQueryValidator : AbstractValidator<GetTopProductsQuery>
{
    public const int MaxLimit = 50;

    public GetTopProductsQueryValidator(TimeProvider clock)
    {
        this.AddReportRangeRules(clock);
        RuleFor(x => x.Limit).InclusiveBetween(1, MaxLimit);
        RuleFor(x => x.SortBy).IsInEnum();
    }
}

public record TopProductsReportDto(
    DateOnly From,
    DateOnly To,
    TopProductsSort SortBy,
    decimal TotalRevenue,
    int TotalUnits,
    IReadOnlyList<TopProductDto> Items);

/// <param name="RevenueShare">Porcentaje de los ingresos del rango (0–100).</param>
public record TopProductDto(
    Guid ProductId, string Sku, string Name, int Units, decimal Revenue, int Orders, decimal RevenueShare);
