using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Common.Exceptions;
using OrderFlow.Application.Common.Interfaces;
using OrderFlow.Application.Features.Orders.Common;
using OrderFlow.Domain.Entities;

namespace OrderFlow.Application.Features.Orders.ChangeStatus;

/// <summary>
/// Las transiciones comparten el mismo flujo (cargar → aplicar regla de dominio →
/// guardar), así que un solo handler atiende los cuatro comandos. Las reglas viven en
/// la entidad Order; aquí solo se orquesta.
/// </summary>
public class OrderStatusCommandsHandler :
    IRequestHandler<ConfirmOrderCommand, OrderDto>,
    IRequestHandler<ShipOrderCommand, OrderDto>,
    IRequestHandler<DeliverOrderCommand, OrderDto>,
    IRequestHandler<CancelOrderCommand, OrderDto>
{
    private readonly IAppDbContext _db;
    private readonly TimeProvider _clock;

    public OrderStatusCommandsHandler(IAppDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public Task<OrderDto> Handle(ConfirmOrderCommand request, CancellationToken cancellationToken) =>
        ApplyAsync(request.OrderId, (order, now) => order.Confirm(now), cancellationToken);

    public Task<OrderDto> Handle(ShipOrderCommand request, CancellationToken cancellationToken) =>
        ApplyAsync(request.OrderId, (order, now) => order.Ship(now), cancellationToken);

    public Task<OrderDto> Handle(DeliverOrderCommand request, CancellationToken cancellationToken) =>
        ApplyAsync(request.OrderId, (order, now) => order.Deliver(now), cancellationToken);

    public Task<OrderDto> Handle(CancelOrderCommand request, CancellationToken cancellationToken) =>
        ApplyAsync(request.OrderId, (order, now) => order.Cancel(now, request.Reason), cancellationToken);

    private async Task<OrderDto> ApplyAsync(
        Guid orderId, Action<Order, DateTime> transition, CancellationToken cancellationToken)
    {
        // Despachar y cancelar mueven inventario, así que se carga el grafo completo.
        // El token xmin del inventario detecta si otra petición lo modificó en paralelo (409).
        var order = await _db.Orders
            .Include(o => o.Items)
                .ThenInclude(i => i.Product)
                    .ThenInclude(p => p.Inventory)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new NotFoundException("Pedido", orderId);

        transition(order, _clock.GetUtcNow().UtcDateTime);

        await _db.SaveChangesAsync(cancellationToken);

        return (await _db.FindOrderDtoAsync(orderId, cancellationToken))!;
    }
}
