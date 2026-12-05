using MediatR;
using OrderFlow.Application.Features.Products.Common;

namespace OrderFlow.Application.Features.Products.CreateProduct;

public record CreateProductCommand(
    string Sku,
    string Name,
    string? Description,
    decimal UnitPrice,
    int InitialStock,
    int ReorderPoint) : IRequest<ProductDto>;
