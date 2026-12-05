using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Common.Exceptions;
using OrderFlow.Application.Common.Interfaces;
using OrderFlow.Application.Features.Products.Common;

namespace OrderFlow.Application.Features.Products.UpdateProduct;

public class UpdateProductCommandHandler : IRequestHandler<UpdateProductCommand, ProductDto>
{
    private readonly IAppDbContext _db;

    public UpdateProductCommandHandler(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<ProductDto> Handle(
        UpdateProductCommand request, CancellationToken cancellationToken)
    {
        var product = await _db.Products
            .Include(p => p.Inventory)
            .FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException("Producto", request.Id);

        product.Name = request.Name;
        product.Description = request.Description;
        product.UnitPrice = request.UnitPrice;
        product.IsActive = request.IsActive;

        // Si el punto de reorden cambia, también se actualiza el inventario: su token xmin
        // detecta si otra petición lo modificó en paralelo (409).
        product.Inventory!.SetReorderPoint(request.ReorderPoint);

        await _db.SaveChangesAsync(cancellationToken);

        return ProductDto.FromEntity(product);
    }
}
