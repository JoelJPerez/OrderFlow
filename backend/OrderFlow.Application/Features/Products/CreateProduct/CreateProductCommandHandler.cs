using MediatR;
using OrderFlow.Application.Common.Exceptions;
using OrderFlow.Application.Common.Interfaces;
using OrderFlow.Application.Features.Products.Common;
using OrderFlow.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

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

        var product = new Product
        {
            Sku = request.Sku,
            Name = request.Name,
            Description = request.Description,
            UnitPrice = request.UnitPrice,
            Inventory = new InventoryItem
            {
                QuantityOnHand = request.InitialStock,
                QuantityReserved = 0
            }
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync(cancellationToken);

        return new ProductDto(
            product.Id, product.Sku, product.Name, product.Description,
            product.UnitPrice, product.IsActive,
            product.Inventory.QuantityOnHand,
            product.Inventory.QuantityReserved,
            product.Inventory.QuantityAvailable);
    }
}
