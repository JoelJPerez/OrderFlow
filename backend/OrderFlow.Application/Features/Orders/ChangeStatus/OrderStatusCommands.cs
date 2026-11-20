using FluentValidation;
using MediatR;
using OrderFlow.Application.Features.Orders.Common;

namespace OrderFlow.Application.Features.Orders.ChangeStatus;

// Un comando por intención de negocio (no un genérico "UpdateStatus"): cada uno se
// autoriza, se audita y evoluciona por separado. Todos devuelven el pedido actualizado.

public record ConfirmOrderCommand(Guid OrderId) : IRequest<OrderDto>;

public record ShipOrderCommand(Guid OrderId) : IRequest<OrderDto>;

public record DeliverOrderCommand(Guid OrderId) : IRequest<OrderDto>;

public record CancelOrderCommand(Guid OrderId, string? Reason) : IRequest<OrderDto>;

public class CancelOrderCommandValidator : AbstractValidator<CancelOrderCommand>
{
    public CancelOrderCommandValidator()
    {
        RuleFor(x => x.Reason).MaximumLength(500);
    }
}
