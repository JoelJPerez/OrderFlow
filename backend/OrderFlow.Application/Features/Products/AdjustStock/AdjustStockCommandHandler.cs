using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Common.Exceptions;
using OrderFlow.Application.Common.Interfaces;
using OrderFlow.Application.Features.Products.Common;

namespace OrderFlow.Application.Features.Products.AdjustStock;

public class AdjustStockCommandHandler : IRequestHandler<AdjustStockCommand, ProductDto>
{
    private readonly IAppDbContext _db;
    private readonly TimeProvider _clock;

    public AdjustStockCommandHandler(IAppDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<ProductDto> Handle(AdjustStockCommand request, CancellationToken cancellationToken)
    {
        var product = await _db.Products
            .Include(p => p.Inventory)
            .FirstOrDefaultAsync(p => p.Id == request.ProductId, cancellationToken)
            ?? throw new NotFoundException("Producto", request.ProductId);

        var inventory = product.Inventory
            ?? throw new InvalidOperationException($"El producto '{product.Sku}' no tiene inventario.");

        // La regla (no bajar del stock reservado) vive en el dominio, que además registra el
        // movimiento en el kardex. Si otra petición modificó este inventario entre la lectura
        // y el guardado, xmin lo detecta → 409.
        inventory.AdjustStock(request.QuantityChange, _clock.GetUtcNow().UtcDateTime);
        await _db.SaveChangesAsync(cancellationToken);

        return ProductDto.FromEntity(product);
    }
}
