using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderFlow.API.Authorization;
using OrderFlow.Application.Common.Models;
using OrderFlow.Application.Features.Orders.ChangeStatus;
using OrderFlow.Application.Features.Orders.Common;
using OrderFlow.Application.Features.Orders.CreateOrder;
using OrderFlow.Application.Features.Orders.GetOrderById;
using OrderFlow.Application.Features.Orders.GetOrders;
using OrderFlow.Domain.Entities;

namespace OrderFlow.API.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly ISender _sender;

    public OrdersController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<OrderSummaryDto>>> GetOrders(
        [FromQuery] OrderStatus? status,
        [FromQuery] string? search,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => Ok(await _sender.Send(
            new GetOrdersQuery(status, search, from, to, page, pageSize), ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderDto>> GetOrderById(Guid id, CancellationToken ct)
        => Ok(await _sender.Send(new GetOrderByIdQuery(id), ct));

    [HttpPost]
    [Authorize(Policy = Policies.ManageOrders)]
    public async Task<ActionResult<OrderDto>> CreateOrder(
        CreateOrderCommand command, CancellationToken ct)
    {
        var order = await _sender.Send(command, ct);
        return CreatedAtAction(nameof(GetOrderById), new { id = order.Id }, order);
    }

    // Transiciones de estado: un endpoint por acción de negocio (no un PATCH de "status")

    [HttpPost("{id:guid}/confirm")]
    [Authorize(Policy = Policies.ManageOrders)]
    public async Task<ActionResult<OrderDto>> Confirm(Guid id, CancellationToken ct)
        => Ok(await _sender.Send(new ConfirmOrderCommand(id), ct));

    [HttpPost("{id:guid}/ship")]
    [Authorize(Policy = Policies.ManageOrders)]
    public async Task<ActionResult<OrderDto>> Ship(Guid id, CancellationToken ct)
        => Ok(await _sender.Send(new ShipOrderCommand(id), ct));

    [HttpPost("{id:guid}/deliver")]
    [Authorize(Policy = Policies.ManageOrders)]
    public async Task<ActionResult<OrderDto>> Deliver(Guid id, CancellationToken ct)
        => Ok(await _sender.Send(new DeliverOrderCommand(id), ct));

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = Policies.ManageOrders)]
    public async Task<ActionResult<OrderDto>> Cancel(
        Guid id, CancelOrderRequest? request, CancellationToken ct)
        => Ok(await _sender.Send(new CancelOrderCommand(id, request?.Reason), ct));
}

public record CancelOrderRequest(string? Reason);
