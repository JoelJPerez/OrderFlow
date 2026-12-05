using OrderFlow.Domain.Common;
using OrderFlow.Domain.Entities;
using static OrderFlow.Domain.Tests.TestData;

namespace OrderFlow.Domain.Tests;

public class OrderStateMachineTests
{
    // Tabla esperada escrita a mano a propósito: si alguien cambia la tabla del dominio,
    // este test obliga a confirmar que el cambio de negocio es intencional.
    private static readonly HashSet<(OrderStatus From, OrderStatus To)> Allowed =
    [
        (OrderStatus.Draft, OrderStatus.Confirmed),
        (OrderStatus.Draft, OrderStatus.Cancelled),
        (OrderStatus.Confirmed, OrderStatus.Shipped),
        (OrderStatus.Confirmed, OrderStatus.Cancelled),
        (OrderStatus.Shipped, OrderStatus.Delivered)
    ];

    public static TheoryData<OrderStatus, OrderStatus, bool> AllPairs()
    {
        var data = new TheoryData<OrderStatus, OrderStatus, bool>();
        foreach (var from in Enum.GetValues<OrderStatus>())
            foreach (var to in Enum.GetValues<OrderStatus>())
                data.Add(from, to, Allowed.Contains((from, to)));

        return data;
    }

    // Draft no tiene acción que lleve a él (es el estado inicial)
    public static TheoryData<OrderStatus, OrderStatus, bool> PairsWithAction()
    {
        var data = new TheoryData<OrderStatus, OrderStatus, bool>();
        foreach (var from in Enum.GetValues<OrderStatus>())
            foreach (var to in Enum.GetValues<OrderStatus>().Where(s => s != OrderStatus.Draft))
                data.Add(from, to, Allowed.Contains((from, to)));

        return data;
    }

    [Theory]
    [MemberData(nameof(AllPairs))]
    public void Transition_table_matches_the_business_rules(OrderStatus from, OrderStatus to, bool allowed)
    {
        var order = new Order { Status = from };

        Assert.Equal(allowed, order.CanTransitionTo(to));
        Assert.Equal(allowed, Order.AllowedTransitionsFrom(from).Contains(to));
    }

    [Theory]
    [MemberData(nameof(PairsWithAction))]
    public void Transition_methods_enforce_the_table(OrderStatus from, OrderStatus to, bool allowed)
    {
        var product = Product(onHand: 10);
        var order = OrderIn(from, product);
        var inventory = product.Inventory!;
        var stockBefore = (inventory.QuantityOnHand, inventory.QuantityReserved);

        if (allowed)
        {
            Apply(order, to);
            Assert.Equal(to, order.Status);
        }
        else
        {
            Assert.Throws<DomainException>(() => Apply(order, to));
            // Una transición rechazada no cambia el estado ni toca el inventario
            Assert.Equal(from, order.Status);
            Assert.Equal(stockBefore, (inventory.QuantityOnHand, inventory.QuantityReserved));
        }
    }

    [Theory]
    [InlineData(OrderStatus.Delivered)]
    [InlineData(OrderStatus.Cancelled)]
    public void Final_states_allow_no_transitions(OrderStatus status)
    {
        Assert.Empty(Order.AllowedTransitionsFrom(status));
    }

    [Fact]
    public void AddLine_reserves_stock_and_updates_the_total()
    {
        var bolts = Product("BOLT", onHand: 50, unitPrice: 18.50m);
        var nuts = Product("NUT", onHand: 80, unitPrice: 9.90m);

        var order = DraftOrder((bolts, 4), (nuts, 10));

        Assert.Equal(4, bolts.Inventory!.QuantityReserved);
        Assert.Equal(46, bolts.Inventory.QuantityAvailable);
        Assert.Equal(10, nuts.Inventory!.QuantityReserved);
        Assert.Equal(4 * 18.50m + 10 * 9.90m, order.Total);
        Assert.Equal(2, order.Items.Count);
    }

    [Fact]
    public void AddLine_without_enough_stock_throws_and_reserves_nothing()
    {
        var drill = Product("DRILL", onHand: 3);
        var order = DraftOrder();

        var ex = Assert.Throws<DomainException>(() => order.AddLine(drill, 4));

        Assert.Contains("Stock insuficiente", ex.Message);
        Assert.Equal(0, drill.Inventory!.QuantityReserved);
        Assert.Empty(order.Items);
        Assert.Equal(0m, order.Total);
    }

    [Fact]
    public void AddLine_rejects_inactive_products()
    {
        var discontinued = Product("SAW-OLD", isActive: false);

        Assert.Throws<DomainException>(() => DraftOrder((discontinued, 1)));
        Assert.Equal(0, discontinued.Inventory!.QuantityReserved);
    }

    [Fact]
    public void AddLine_rejects_the_same_product_twice()
    {
        var helmet = Product("HELMET");
        var order = DraftOrder((helmet, 1));

        Assert.Throws<DomainException>(() => order.AddLine(helmet, 2));
        Assert.Equal(1, helmet.Inventory!.QuantityReserved);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void AddLine_rejects_non_positive_quantities(int quantity)
    {
        var order = DraftOrder();

        Assert.Throws<DomainException>(() => order.AddLine(Product(), quantity));
    }

    [Fact]
    public void AddLine_is_only_allowed_in_draft()
    {
        var order = DraftOrder((Product("A"), 1));
        order.Confirm(Now);

        Assert.Throws<DomainException>(() => order.AddLine(Product("B"), 1));
    }

    [Fact]
    public void Lines_keep_a_snapshot_of_the_product()
    {
        var vest = Product("VEST", unitPrice: 7.80m);
        var order = DraftOrder((vest, 2));

        vest.Name = "Nombre nuevo";
        vest.UnitPrice = 9.99m;

        var line = Assert.Single(order.Items);
        Assert.Equal("Producto VEST", line.ProductName);
        Assert.Equal(7.80m, line.UnitPrice);
        Assert.Equal(15.60m, line.LineTotal);
    }

    [Fact]
    public void Confirm_requires_at_least_one_line()
    {
        var order = DraftOrder();

        Assert.Throws<DomainException>(() => order.Confirm(Now));
        Assert.Equal(OrderStatus.Draft, order.Status);
    }

    [Fact]
    public void Confirm_keeps_the_reservation_and_records_the_time()
    {
        var tape = Product("TAPE", onHand: 100);
        var order = DraftOrder((tape, 20));

        order.Confirm(Now);

        Assert.Equal(Now, order.ConfirmedAt);
        Assert.Equal(100, tape.Inventory!.QuantityOnHand);
        Assert.Equal(20, tape.Inventory.QuantityReserved);
    }

    [Fact]
    public void Ship_turns_the_reservation_into_a_stock_exit()
    {
        var ladder = Product("LADDER", onHand: 25);
        var order = DraftOrder((ladder, 2));
        order.Confirm(Now);

        order.Ship(Now.AddHours(5));

        Assert.Equal(OrderStatus.Shipped, order.Status);
        Assert.Equal(Now.AddHours(5), order.ShippedAt);
        Assert.Equal(23, ladder.Inventory!.QuantityOnHand);
        Assert.Equal(0, ladder.Inventory.QuantityReserved);

        // El despacho queda en el kardex con su fecha y el pedido que lo originó
        var shipment = ladder.Inventory.Movements.Last();
        Assert.Equal((InventoryMovementType.Shipment, -2, Now.AddHours(5), (Guid?)order.Id),
            (shipment.Type, shipment.QuantityChange, shipment.OccurredAt, shipment.OrderId));
    }

    [Fact]
    public void Cancel_leaves_no_movement_in_the_ledger()
    {
        var gloves = Product("GLOVE", onHand: 30);
        var order = DraftOrder((gloves, 12));

        order.Cancel(Now, null);

        Assert.Equal(InventoryMovementType.Opening, Assert.Single(gloves.Inventory!.Movements).Type);
    }

    [Fact]
    public void Deliver_records_the_time()
    {
        var order = DraftOrder((Product(), 1));
        order.Confirm(Now);
        order.Ship(Now);

        order.Deliver(Now.AddDays(2));

        Assert.Equal(OrderStatus.Delivered, order.Status);
        Assert.Equal(Now.AddDays(2), order.DeliveredAt);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Cancel_before_shipping_releases_the_reservation(bool confirmedFirst)
    {
        var gloves = Product("GLOVE", onHand: 30);
        var order = DraftOrder((gloves, 12));
        if (confirmedFirst)
            order.Confirm(Now);

        order.Cancel(Now.AddHours(1), "  El cliente canceló la compra  ");

        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal(Now.AddHours(1), order.CancelledAt);
        Assert.Equal("El cliente canceló la compra", order.CancellationReason);
        Assert.Equal(30, gloves.Inventory!.QuantityOnHand);
        Assert.Equal(0, gloves.Inventory.QuantityReserved);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Cancel_without_a_reason_stores_null(string? reason)
    {
        var order = DraftOrder((Product(), 1));

        order.Cancel(Now, reason);

        Assert.Null(order.CancellationReason);
    }

    private static Order OrderIn(OrderStatus status, Product product)
    {
        var order = DraftOrder((product, 2));

        switch (status)
        {
            case OrderStatus.Draft:
                break;
            case OrderStatus.Confirmed:
                order.Confirm(Now);
                break;
            case OrderStatus.Shipped:
                order.Confirm(Now);
                order.Ship(Now);
                break;
            case OrderStatus.Delivered:
                order.Confirm(Now);
                order.Ship(Now);
                order.Deliver(Now);
                break;
            case OrderStatus.Cancelled:
                order.Cancel(Now, "Prueba");
                break;
        }

        return order;
    }

    private static void Apply(Order order, OrderStatus target)
    {
        switch (target)
        {
            case OrderStatus.Confirmed:
                order.Confirm(Now);
                break;
            case OrderStatus.Shipped:
                order.Ship(Now);
                break;
            case OrderStatus.Delivered:
                order.Deliver(Now);
                break;
            case OrderStatus.Cancelled:
                order.Cancel(Now, null);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(target), target, "Ninguna acción lleva a este estado.");
        }
    }
}
