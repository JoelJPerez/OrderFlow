using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Common.Exceptions;
using OrderFlow.Application.Common.Interfaces;
using OrderFlow.Domain.Common;
using OrderFlow.Domain.Entities;

namespace OrderFlow.Application.Features.Products.DeleteProduct;

public class DeleteProductCommandHandler : IRequestHandler<DeleteProductCommand>
{
    private readonly IAppDbContext _db;

    public DeleteProductCommandHandler(IAppDbContext db)
    {
        _db = db;
    }

    public async Task Handle(DeleteProductCommand request, CancellationToken cancellationToken)
    {
        var product = await _db.Products
            .Include(p => p.Inventory)
            .FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException("Producto", request.Id);

        // Un pedido abierto todavía tiene stock reservado de este producto: eliminarlo
        // dejaría reservas huérfanas que nunca se despachan ni se liberan.
        var hasOpenOrders = await _db.OrderItems.AnyAsync(i =>
                i.ProductId == request.Id &&
                (i.Order.Status == OrderStatus.Draft || i.Order.Status == OrderStatus.Confirmed),
            cancellationToken);

        if (hasOpenOrders)
            throw new DomainException(
                $"El producto '{product.Sku}' tiene pedidos abiertos; despáchalos o cancélalos antes de eliminarlo.");

        // El inventario se elimina en cascada; SaveChanges convierte ambos en soft delete
        _db.Products.Remove(product);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
