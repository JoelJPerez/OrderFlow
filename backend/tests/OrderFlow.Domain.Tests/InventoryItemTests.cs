using OrderFlow.Domain.Common;
using OrderFlow.Domain.Entities;
using static OrderFlow.Domain.Tests.TestData;

namespace OrderFlow.Domain.Tests;

public class InventoryItemTests
{
    private static readonly Guid OrderId = Guid.NewGuid();

    // El saldo inicial entra por el kardex; las reservas no son movimientos físicos
    private static InventoryItem Inventory(int onHand, int reserved = 0)
    {
        var inventory = new InventoryItem();
        inventory.RegisterOpeningStock(onHand, Now.AddDays(-1));
        inventory.QuantityReserved = reserved;
        return inventory;
    }

    private static int LedgerBalance(InventoryItem inventory) =>
        inventory.Movements.Sum(m => m.QuantityChange);

    [Fact]
    public void RegisterOpeningStock_records_the_first_movement()
    {
        var inventory = new InventoryItem();

        inventory.RegisterOpeningStock(40, Now);

        var opening = Assert.Single(inventory.Movements);
        Assert.Equal((InventoryMovementType.Opening, 40, Now, (Guid?)null),
            (opening.Type, opening.QuantityChange, opening.OccurredAt, opening.OrderId));
        Assert.Equal(40, inventory.QuantityOnHand);
    }

    [Fact]
    public void RegisterOpeningStock_of_zero_leaves_no_movement()
    {
        var inventory = new InventoryItem();

        inventory.RegisterOpeningStock(0, Now);

        Assert.Empty(inventory.Movements);
        Assert.Equal(0, inventory.QuantityOnHand);
    }

    [Fact]
    public void RegisterOpeningStock_only_happens_once()
    {
        var inventory = Inventory(onHand: 10);

        Assert.Throws<DomainException>(() => inventory.RegisterOpeningStock(5, Now));
        Assert.Throws<DomainException>(() => new InventoryItem().RegisterOpeningStock(-1, Now));
        Assert.Equal(10, inventory.QuantityOnHand);
    }

    [Fact]
    public void Shipments_and_adjustments_are_recorded_but_reservations_are_not()
    {
        var inventory = Inventory(onHand: 10);

        inventory.TryReserve(4);
        inventory.ReleaseReservation(1);
        inventory.CommitReservation(3, Now, OrderId);
        inventory.AdjustStock(-2, Now.AddHours(1));

        (InventoryMovementType, int, Guid?)[] expected =
        [
            (InventoryMovementType.Opening, 10, null),
            (InventoryMovementType.Shipment, -3, OrderId),
            (InventoryMovementType.Adjustment, -2, null)
        ];
        Assert.Equal(expected, inventory.Movements.Select(m => (m.Type, m.QuantityChange, m.OrderId)));
        Assert.Equal(Now.AddHours(1), inventory.Movements.Last().OccurredAt);
        Assert.Equal(5, inventory.QuantityOnHand);
        Assert.Equal(5, LedgerBalance(inventory));
    }

    [Fact]
    public void A_rejected_operation_leaves_no_movement()
    {
        var inventory = Inventory(onHand: 10, reserved: 4);

        Assert.Throws<DomainException>(() => inventory.AdjustStock(-7, Now));
        Assert.Throws<DomainException>(() => inventory.CommitReservation(5, Now, OrderId));

        Assert.Single(inventory.Movements);
    }

    [Fact]
    public void TryReserve_within_available_reserves()
    {
        var inventory = Inventory(onHand: 10, reserved: 4);

        Assert.True(inventory.TryReserve(6));

        Assert.Equal(10, inventory.QuantityReserved);
        Assert.Equal(0, inventory.QuantityAvailable);
    }

    [Theory]
    [InlineData(7)]
    [InlineData(0)]
    [InlineData(-1)]
    public void TryReserve_out_of_range_changes_nothing(int quantity)
    {
        var inventory = Inventory(onHand: 10, reserved: 4);

        Assert.False(inventory.TryReserve(quantity));

        Assert.Equal(4, inventory.QuantityReserved);
    }

    [Fact]
    public void ReleaseReservation_returns_units_to_available()
    {
        var inventory = Inventory(onHand: 10, reserved: 4);

        inventory.ReleaseReservation(3);

        Assert.Equal(1, inventory.QuantityReserved);
        Assert.Equal(10, inventory.QuantityOnHand);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(0)]
    [InlineData(-2)]
    public void ReleaseReservation_out_of_range_throws(int quantity)
    {
        var inventory = Inventory(onHand: 10, reserved: 4);

        Assert.Throws<DomainException>(() => inventory.ReleaseReservation(quantity));
        Assert.Equal(4, inventory.QuantityReserved);
    }

    [Fact]
    public void CommitReservation_takes_units_out_of_the_warehouse()
    {
        var inventory = Inventory(onHand: 10, reserved: 4);

        inventory.CommitReservation(4, Now, OrderId);

        Assert.Equal(6, inventory.QuantityOnHand);
        Assert.Equal(0, inventory.QuantityReserved);
        Assert.Equal(6, inventory.QuantityAvailable);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(0)]
    public void CommitReservation_out_of_range_throws(int quantity)
    {
        var inventory = Inventory(onHand: 10, reserved: 4);

        Assert.Throws<DomainException>(() => inventory.CommitReservation(quantity, Now, OrderId));
        Assert.Equal((10, 4), (inventory.QuantityOnHand, inventory.QuantityReserved));
    }

    [Theory]
    [InlineData(25, 35)]
    [InlineData(-6, 4)]
    public void AdjustStock_moves_the_physical_stock(int change, int expectedOnHand)
    {
        var inventory = Inventory(onHand: 10, reserved: 4);

        inventory.AdjustStock(change, Now);

        Assert.Equal(expectedOnHand, inventory.QuantityOnHand);
        Assert.Equal(4, inventory.QuantityReserved);
    }

    [Fact]
    public void AdjustStock_cannot_go_below_the_reserved_units()
    {
        var inventory = Inventory(onHand: 10, reserved: 4);

        var ex = Assert.Throws<DomainException>(() => inventory.AdjustStock(-7, Now));

        Assert.Contains("reservadas", ex.Message);
        Assert.Equal(10, inventory.QuantityOnHand);
    }

    [Fact]
    public void AdjustStock_rejects_zero()
    {
        Assert.Throws<DomainException>(() => Inventory(onHand: 10).AdjustStock(0, Now));
    }

    [Theory]
    [InlineData(50, 0, 20, false)]
    [InlineData(21, 0, 20, false)]
    [InlineData(20, 0, 20, true)]   // en el punto de reorden ya hay que reabastecer
    [InlineData(30, 15, 20, true)]  // se compara lo disponible (15), no lo físico (30)
    [InlineData(0, 0, 0, true)]     // agotado siempre es stock bajo
    [InlineData(5, 0, 0, false)]
    public void IsLowStock_compares_available_against_the_reorder_point(
        int onHand, int reserved, int reorderPoint, bool expected)
    {
        var inventory = Inventory(onHand, reserved);
        inventory.SetReorderPoint(reorderPoint);

        Assert.Equal(expected, inventory.IsLowStock);
    }

    [Fact]
    public void SetReorderPoint_rejects_negative_values()
    {
        var inventory = Inventory(onHand: 10);
        inventory.SetReorderPoint(8);

        Assert.Throws<DomainException>(() => inventory.SetReorderPoint(-1));
        Assert.Equal(8, inventory.ReorderPoint);
    }

    [Fact]
    public void Invariant_holds_under_any_sequence_of_operations()
    {
        // Secuencia pseudoaleatoria con semilla fija: reproducible y sin dependencias extra
        var random = new Random(2026);
        var inventory = Inventory(onHand: 50);

        for (var step = 0; step < 5_000; step++)
        {
            var quantity = random.Next(-20, 40);
            try
            {
                switch (random.Next(4))
                {
                    case 0: inventory.TryReserve(quantity); break;
                    case 1: inventory.ReleaseReservation(quantity); break;
                    case 2: inventory.CommitReservation(quantity, Now, OrderId); break;
                    default: inventory.AdjustStock(quantity, Now); break;
                }
            }
            catch (DomainException)
            {
                // Las operaciones inválidas se rechazan; lo que importa es el estado final
            }

            Assert.InRange(inventory.QuantityReserved, 0, inventory.QuantityOnHand);
            Assert.True(inventory.QuantityAvailable >= 0, $"Disponible negativo en el paso {step}.");
            // El kardex y el saldo nunca se separan: la suma de los movimientos es el stock físico
            Assert.Equal(inventory.QuantityOnHand, LedgerBalance(inventory));
        }
    }
}
