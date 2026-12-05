using MediatR;
using OrderFlow.Application.Features.Products.Common;

namespace OrderFlow.Application.Features.Products.UpdateProduct;

public record UpdateProductCommand(
    Guid Id,
    string Name,
    string? Description,
    decimal UnitPrice,
    bool IsActive,
    int ReorderPoint) : IRequest<ProductDto>;
