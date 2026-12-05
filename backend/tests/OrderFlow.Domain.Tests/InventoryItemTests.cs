using OrderFlow.Domain.Common;
using OrderFlow.Domain.Entities;

namespace OrderFlow.Domain.Tests;

public class InventoryItemTests
{
    private static InventoryItem Inventory(int onHand, int reserved = 0) =>
        new() { QuantityOnHand = onHand, QuantityReserved = reserved };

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

        inventory.CommitReservation(4);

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

        Assert.Throws<DomainException>(() => inventory.CommitReservation(quantity));
        Assert.Equal((10, 4), (inventory.QuantityOnHand, inventory.QuantityReserved));
    }

    [Theory]
    [InlineData(25, 35)]
    [InlineData(-6, 4)]
    public void AdjustStock_moves_the_physical_stock(int change, int expectedOnHand)
    {
        var inventory = Inventory(onHand: 10, reserved: 4);

        inventory.AdjustStock(change);

        Assert.Equal(expectedOnHand, inventory.QuantityOnHand);
        Assert.Equal(4, inventory.QuantityReserved);
    }

    [Fact]
    public void AdjustStock_cannot_go_below_the_reserved_units()
    {
        var inventory = Inventory(onHand: 10, reserved: 4);

        var ex = Assert.Throws<DomainException>(() => inventory.AdjustStock(-7));

        Assert.Contains("reservadas", ex.Message);
        Assert.Equal(10, inventory.QuantityOnHand);
    }

    [Fact]
    public void AdjustStock_rejects_zero()
    {
        Assert.Throws<DomainException>(() => Inventory(onHand: 10).AdjustStock(0));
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
                    case 2: inventory.CommitReservation(quantity); break;
                    default: inventory.AdjustStock(quantity); break;
                }
            }
            catch (DomainException)
            {
                // Las operaciones inválidas se rechazan; lo que importa es el estado final
            }

            Assert.InRange(inventory.QuantityReserved, 0, inventory.QuantityOnHand);
            Assert.True(inventory.QuantityAvailable >= 0, $"Disponible negativo en el paso {step}.");
        }
    }
}
