using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Common.Exceptions;
using OrderFlow.Application.Common.Interfaces;
using OrderFlow.Application.Features.Products.Common;

namespace OrderFlow.Application.Features.Products.GetProductById;

public class GetProductByIdQueryHandler : IRequestHandler<GetProductByIdQuery, ProductDto>
{
    private readonly IAppDbContext _db;

    public GetProductByIdQueryHandler(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<ProductDto> Handle(
        GetProductByIdQuery request, CancellationToken cancellationToken)
    {
        var dto = await _db.Products
            .AsNoTracking()
            .Where(p => p.Id == request.Id)
            .Select(p => new ProductDto(
                p.Id, p.Sku, p.Name, p.Description,
                p.UnitPrice, p.IsActive,
                p.Inventory!.QuantityOnHand,
                p.Inventory.QuantityReserved,
                p.Inventory.QuantityOnHand - p.Inventory.QuantityReserved))
            .FirstOrDefaultAsync(cancellationToken);

        return dto ?? throw new NotFoundException("Producto", request.Id);
    }
}
