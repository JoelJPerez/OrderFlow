using MediatR;
using OrderFlow.Application.Common.Models;
using OrderFlow.Application.Features.Products.Common;

namespace OrderFlow.Application.Features.Products.GetProducts;

public record GetProductsQuery(
    string? Search = null,
    bool IncludeInactive = false,
    int Page = 1,
    int PageSize = 20) : IRequest<PagedResult<ProductDto>>;
