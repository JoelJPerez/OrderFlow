using MediatR;
using OrderFlow.Application.Common.Interfaces;
using OrderFlow.Application.Features.Orders.Common;

namespace OrderFlow.Application.Features.Orders.CreateOrder;

/// <summary>
/// Crea un pedido en borrador reservando stock. Es transaccional porque ejecuta varias
/// sentencias que deben ser atómicas: numeración, reservas e inserción del pedido.
/// </summary>
public record CreateOrderCommand(
    string CustomerName,
    string? CustomerEmail,
    IReadOnlyList<CreateOrderLine> Lines) : IRequest<OrderDto>, ITransactionalRequest;

public record CreateOrderLine(Guid ProductId, int Quantity);
