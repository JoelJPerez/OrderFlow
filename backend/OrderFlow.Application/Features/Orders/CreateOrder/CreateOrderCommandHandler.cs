using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Common.Exceptions;
using OrderFlow.Application.Common.Interfaces;
using OrderFlow.Application.Features.Orders.Common;
using OrderFlow.Domain.Entities;

namespace OrderFlow.Application.Features.Orders.CreateOrder;

public class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, OrderDto>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IOrderNumberGenerator _orderNumbers;

    public CreateOrderCommandHandler(
        IAppDbContext db, ICurrentUserService currentUser, IOrderNumberGenerator orderNumbers)
    {
        _db = db;
        _currentUser = currentUser;
        _orderNumbers = orderNumbers;
    }

    public async Task<OrderDto> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId
            ?? throw new UnauthorizedException("No se pudo identificar al usuario de la petición.");

        // 1) El número va PRIMERO: su UPDATE bloquea la fila del tenant hasta el commit, así
        //    los pedidos concurrentes del mismo tenant se serializan y la lectura de inventario
        //    de abajo ya ve las reservas que confirmaron los pedidos anteriores.
        var orderNumber = await _orderNumbers.NextAsync(cancellationToken);

        // 2) Productos con su inventario. El query filter garantiza que sean del tenant actual:
        //    un id de otro tenant simplemente "no existe" (404, sin filtrar información).
        var productIds = request.Lines.Select(l => l.ProductId).ToList();
        var products = await _db.Products
            .Include(p => p.Inventory)
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var order = new Order
        {
            OrderNumber = orderNumber,
            CreatedByUserId = userId,
            CustomerName = request.CustomerName.Trim(),
            CustomerEmail = string.IsNullOrWhiteSpace(request.CustomerEmail)
                ? null
                : request.CustomerEmail.Trim().ToLowerInvariant()
        };

        // 3) Cada línea reserva stock en el dominio; sin disponibilidad → DomainException (422)
        foreach (var line in request.Lines)
        {
            if (!products.TryGetValue(line.ProductId, out var product))
                throw new NotFoundException("Producto", line.ProductId);

            order.AddLine(product, line.Quantity);
        }

        _db.Orders.Add(order);
        await _db.SaveChangesAsync(cancellationToken);

        return (await _db.FindOrderDtoAsync(order.Id, cancellationToken))!;
    }
}
