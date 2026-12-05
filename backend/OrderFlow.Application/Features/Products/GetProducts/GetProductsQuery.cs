using MediatR;
using OrderFlow.Application.Common.Models;
using OrderFlow.Application.Features.Products.Common;

namespace OrderFlow.Application.Features.Products.GetProducts;

/// <summary>Listado paginado. LowStockOnly deja solo los productos en o bajo su punto de reorden.</summary>
public record GetProductsQuery(
    string? Search = null,
    bool IncludeInactive = false,
    bool LowStockOnly = false,
    int Page = 1,
    int PageSize = 20) : IRequest<PagedResult<ProductDto>>;
