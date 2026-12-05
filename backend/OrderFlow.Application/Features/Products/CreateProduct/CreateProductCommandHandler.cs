using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Common.Exceptions;
using OrderFlow.Application.Common.Interfaces;
using OrderFlow.Application.Features.Products.Common;
using OrderFlow.Domain.Entities;

namespace OrderFlow.Application.Features.Products.CreateProduct;

public class CreateProductCommandHandler : IRequestHandler<CreateProductCommand, ProductDto>
{
    private readonly IAppDbContext _db;

    public CreateProductCommandHandler(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<ProductDto> Handle(
        CreateProductCommand request, CancellationToken cancellationToken)
    {
        // Nota: sin IgnoreQueryFilters → el "existe" se evalúa SOLO dentro
        // del tenant actual. Dos tenants pueden tener el mismo SKU.
        var skuTaken = await _db.Products
            .AnyAsync(p => p.Sku == request.Sku, cancellationToken);

        if (skuTaken)
            throw new ConflictException($"Ya existe un producto con SKU '{request.Sku}'.");

        var inventory = new InventoryItem
        {
            QuantityOnHand = request.InitialStock,
            QuantityReserved = 0
        };
        inventory.SetReorderPoint(request.ReorderPoint);

        var product = new Product
        {
            Sku = request.Sku,
            Name = request.Name,
            Description = request.Description,
            UnitPrice = request.UnitPrice,
            Inventory = inventory
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync(cancellationToken);

        return ProductDto.FromEntity(product);
    }
}
