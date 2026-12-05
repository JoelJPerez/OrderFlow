using OrderFlow.Domain.Common;

namespace OrderFlow.Domain.Entities;

public class Order : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }

    public string OrderNumber { get; set; } = string.Empty;
    public Guid CreatedByUserId { get; set; }
    public User CreatedBy { get; set; } = null!;

    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerEmail { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Draft;
    public decimal Total { get; set; }

    // Marcas de tiempo del ciclo de vida: alimentan las métricas de fulfillment
    // (tiempo de confirmación, de despacho, de entrega) del módulo de reporting.
    public DateTime? ConfirmedAt { get; set; }
    public DateTime? ShippedAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancellationReason { get; set; }

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();

    // ---- Máquina de estados ----
    // La tabla es la única fuente de verdad de las transiciones válidas: los métodos
    // la consultan y la API la expone para que el frontend no duplique las reglas.
    private static readonly Dictionary<OrderStatus, OrderStatus[]> Transitions = new()
    {
        [OrderStatus.Draft] = [OrderStatus.Confirmed, OrderStatus.Cancelled],
        [OrderStatus.Confirmed] = [OrderStatus.Shipped, OrderStatus.Cancelled],
        [OrderStatus.Shipped] = [OrderStatus.Delivered],
        [OrderStatus.Delivered] = [],
        [OrderStatus.Cancelled] = []
    };

    public static IReadOnlyList<OrderStatus> AllowedTransitionsFrom(OrderStatus status) =>
        Transitions[status];

    /// <summary>
    /// Un pedido cuenta como venta desde que se confirma: un borrador todavía puede cambiar y
    /// uno cancelado no se cobra. Lo usan el dashboard y la analítica, así ambos cuadran.
    /// </summary>
    public static readonly OrderStatus[] SaleStatuses =
        [OrderStatus.Confirmed, OrderStatus.Shipped, OrderStatus.Delivered];

    public bool CanTransitionTo(OrderStatus target) => Transitions[Status].Contains(target);

    /// <summary>
    /// Agrega una línea reservando stock en el mismo paso: si no hay disponibilidad
    /// el pedido no se puede armar, así que nunca existen pedidos sobrevendidos.
    /// Requiere el producto cargado con su inventario.
    /// </summary>
    public void AddLine(Product product, int quantity)
    {
        if (Status != OrderStatus.Draft)
            throw new DomainException("Solo se pueden agregar líneas a un pedido en borrador.");
        if (quantity <= 0)
            throw new DomainException("La cantidad debe ser mayor que cero.");
        if (!product.IsActive)
            throw new DomainException($"El producto '{product.Sku}' está inactivo y no se puede vender.");
        if (Items.Any(i => i.ProductId == product.Id))
            throw new DomainException($"El producto '{product.Sku}' ya está en el pedido.");

        var inventory = product.Inventory
            ?? throw new InvalidOperationException($"El inventario del producto '{product.Sku}' no está cargado.");

        if (!inventory.TryReserve(quantity))
            throw new DomainException(
                $"Stock insuficiente para '{product.Sku}': solicitado {quantity}, disponible {inventory.QuantityAvailable}.");

        Items.Add(new OrderItem
        {
            TenantId = TenantId,
            ProductId = product.Id,
            Product = product,
            Sku = product.Sku,
            ProductName = product.Name,
            Quantity = quantity,
            UnitPrice = product.UnitPrice
        });

        Total = Items.Sum(i => i.LineTotal);
    }

    public void Confirm(DateTime utcNow)
    {
        EnsureCanTransitionTo(OrderStatus.Confirmed);
        if (Items.Count == 0)
            throw new DomainException("No se puede confirmar un pedido sin líneas.");

        Status = OrderStatus.Confirmed;
        ConfirmedAt = utcNow;
    }

    /// <summary>Despacho: la reserva se convierte en salida física de bodega.</summary>
    public void Ship(DateTime utcNow)
    {
        EnsureCanTransitionTo(OrderStatus.Shipped);
        foreach (var item in Items)
            InventoryOf(item).CommitReservation(item.Quantity, utcNow, Id);

        Status = OrderStatus.Shipped;
        ShippedAt = utcNow;
    }

    public void Deliver(DateTime utcNow)
    {
        EnsureCanTransitionTo(OrderStatus.Delivered);
        Status = OrderStatus.Delivered;
        DeliveredAt = utcNow;
    }

    /// <summary>Cancelación: solo antes del despacho, y devuelve el stock reservado.</summary>
    public void Cancel(DateTime utcNow, string? reason)
    {
        EnsureCanTransitionTo(OrderStatus.Cancelled);
        foreach (var item in Items)
            InventoryOf(item).ReleaseReservation(item.Quantity);

        Status = OrderStatus.Cancelled;
        CancelledAt = utcNow;
        CancellationReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
    }

    private void EnsureCanTransitionTo(OrderStatus target)
    {
        if (!CanTransitionTo(target))
            throw new DomainException(
                $"Transición inválida: un pedido en estado {Status} no puede pasar a {target}.");
    }

    private static InventoryItem InventoryOf(OrderItem item) =>
        item.Product?.Inventory
        ?? throw new InvalidOperationException(
            $"El inventario del producto '{item.Sku}' no está cargado; incluye Items.Product.Inventory.");
}

public enum OrderStatus
{
    Draft,      // creado: el stock queda reservado
    Confirmed,  // confirmado por el cliente: el stock sigue reservado
    Shipped,    // despachado: la reserva se descuenta del stock físico
    Delivered,  // entregado: estado final
    Cancelled   // cancelado antes del despacho: la reserva se libera
}
