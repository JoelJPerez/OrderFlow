using OrderFlow.Domain.Entities;

namespace OrderFlow.Application.Features.Orders.Common;

public record OrderItemDto(
    Guid ProductId,
    string Sku,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);

public record OrderDto(
    Guid Id,
    string OrderNumber,
    string CustomerName,
    string? CustomerEmail,
    OrderStatus Status,
    decimal Total,
    DateTime CreatedAt,
    DateTime? ConfirmedAt,
    DateTime? ShippedAt,
    DateTime? DeliveredAt,
    DateTime? CancelledAt,
    string? CancellationReason,
    Guid CreatedByUserId,
    string? CreatedByName,
    IReadOnlyList<OrderItemDto> Items,
    // Transiciones válidas desde el estado actual: el frontend decide qué botones
    // mostrar sin duplicar las reglas de la máquina de estados.
    IReadOnlyList<OrderStatus> AllowedTransitions);

public record OrderSummaryDto(
    Guid Id,
    string OrderNumber,
    string CustomerName,
    OrderStatus Status,
    decimal Total,
    int ItemCount,
    DateTime CreatedAt);
