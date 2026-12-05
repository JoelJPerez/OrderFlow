using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Features.Orders.Common;
using OrderFlow.Domain.Entities;

namespace OrderFlow.Infrastructure.Persistence.Seed;

/// <summary>
/// Datos demo para desarrollo: dos tenants con usuarios por rol, catálogo con stock e
/// historial de ~60 días de pedidos en todos los estados. Los pedidos se construyen con
/// los métodos del dominio (AddLine, Confirm, Ship...), así el inventario queda
/// consistente con las reservas y despachos. Solo corre sobre una base sin tenants.
/// </summary>
public static class DemoDataSeeder
{
    public const string DemoPassword = "Password123!";

    private sealed record UserSeed(string Email, string FullName, UserRole Role);

    private sealed record ProductSeed(
        string Sku, string Name, decimal UnitPrice, int Stock, int MaxPerOrder,
        int ReorderPoint, bool IsActive = true);

    private sealed record CustomerSeed(string Name, string Email);

    private sealed record TenantSeed(
        string Name,
        string Slug,
        UserSeed[] Users,
        ProductSeed[] Products,
        CustomerSeed[] Customers,
        int OrderCount);

    private static readonly TenantSeed[] Tenants =
    [
        new("Acme Corp", "acme",
            [
                new("admin@acme.com", "Laura Gómez", UserRole.Admin),
                new("operator@acme.com", "Carlos Ruiz", UserRole.Operator),
                new("viewer@acme.com", "Ana Torres", UserRole.Viewer)
            ],
            [
                // Puntos de reorden pensados para que el demo muestre stock bajo en un par de SKU
                new("ACME-BOLT-M8", "Perno hexagonal M8 x 40 mm (caja x100)", 18.50m, 400, 12, ReorderPoint: 100),
                new("ACME-NUT-M8", "Tuerca hexagonal M8 (caja x100)", 9.90m, 500, 12, ReorderPoint: 120),
                new("ACME-GLOVE-L", "Guantes de nitrilo talla L (caja x50)", 12.75m, 300, 10, ReorderPoint: 80),
                new("ACME-HELMET", "Casco de seguridad dieléctrico", 24.00m, 120, 6, ReorderPoint: 40),
                new("ACME-DRILL-18V", "Taladro inalámbrico 18 V", 129.00m, 40, 2, ReorderPoint: 30),
                new("ACME-TAPE-50", "Cinta de enmascarar 50 mm", 3.40m, 800, 20, ReorderPoint: 200),
                new("ACME-VEST-HV", "Chaleco reflectivo de alta visibilidad", 7.80m, 250, 10, ReorderPoint: 60),
                new("ACME-LADDER-6", "Escalera de aluminio de 6 pasos", 89.90m, 25, 2, ReorderPoint: 20),
                new("ACME-SAW-OLD", "Sierra circular 7¼\" (descontinuada)", 149.00m, 0, 0, ReorderPoint: 0, IsActive: false)
            ],
            [
                new("Constructora Horizonte", "compras@constructorahorizonte.example"),
                new("Ferretería La Esquina", "pedidos@ferreterialaesquina.example"),
                new("Logística Costa Norte", "abastecimiento@costanorte.example"),
                new("Talleres Metálicos del Caribe", "compras@tallerescaribe.example"),
                new("Obras y Montajes del Atlántico", "suministros@omatlantico.example")
            ],
            OrderCount: 36),

        new("Globex Inc", "globex",
            [
                new("admin@globex.com", "Pedro Martínez", UserRole.Admin),
                new("operator@globex.com", "Sofía Herrera", UserRole.Operator)
            ],
            [
                new("GLX-MON-27", "Monitor 27\" QHD", 279.00m, 60, 3, ReorderPoint: 15),
                new("GLX-KB-MECH", "Teclado mecánico", 69.00m, 150, 5, ReorderPoint: 30),
                new("GLX-MOUSE-WL", "Mouse inalámbrico", 19.90m, 300, 8, ReorderPoint: 60),
                new("GLX-DOCK-USBC", "Dock USB-C 8 en 1", 89.00m, 80, 4, ReorderPoint: 20),
                new("GLX-CHAIR-ERG", "Silla ergonómica", 219.00m, 35, 2, ReorderPoint: 30),
                new("GLX-HEADSET", "Diadema con cancelación de ruido", 99.00m, 70, 4, ReorderPoint: 20)
            ],
            [
                new("Estudio Contable Andes", "admin@contableandes.example"),
                new("Agencia Digital Pixel", "compras@pixel.example"),
                new("Clínica Dental Sonrisa", "gerencia@sonrisa.example"),
                new("Coworking Central", "operaciones@coworkingcentral.example")
            ],
            OrderCount: 14)
    ];

    private static readonly string[] CancellationReasons =
    [
        "El cliente canceló la compra",
        "Pedido duplicado",
        "Presupuesto no aprobado por el cliente"
    ];

    /// <returns>true si cargó datos; false si la base ya tenía tenants.</returns>
    public static async Task<bool> SeedAsync(
        AppDbContext db, TimeProvider clock, CancellationToken cancellationToken = default)
    {
        // Sin tenant en contexto (arranque): IgnoreQueryFilters y TenantId explícito en todo
        if (await db.Tenants.IgnoreQueryFilters().AnyAsync(cancellationToken))
            return false;

        var now = clock.GetUtcNow().UtcDateTime;
        var random = new Random(2026); // determinista: mismos datos en cada máquina
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(DemoPassword);

        foreach (var seed in Tenants)
            AddTenant(db, seed, random, now, passwordHash);

        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static void AddTenant(
        AppDbContext db, TenantSeed seed, Random random, DateTime now, string passwordHash)
    {
        var since = now.AddDays(-90);
        var tenant = new Tenant { Name = seed.Name, Slug = seed.Slug, CreatedAt = since };
        db.Tenants.Add(tenant);

        var users = seed.Users
            .Select(u => new User
            {
                TenantId = tenant.Id,
                Email = u.Email,
                FullName = u.FullName,
                Role = u.Role,
                PasswordHash = passwordHash,
                CreatedAt = since
            })
            .ToList();
        db.Users.AddRange(users);

        var products = seed.Products
            .Select(p => (Seed: p, Entity: new Product
            {
                TenantId = tenant.Id,
                Sku = p.Sku,
                Name = p.Name,
                UnitPrice = p.UnitPrice,
                IsActive = p.IsActive,
                CreatedAt = since,
                Inventory = OpenInventory(tenant.Id, p, since)
            }))
            .ToList();
        db.Products.AddRange(products.Select(p => p.Entity));

        var sellable = products.Where(p => p.Seed.IsActive).ToList();
        var creators = users.Where(u => u.Role != UserRole.Viewer).ToList();

        // Fechas ordenadas → números de pedido cronológicos. Un 25% en los últimos 3 días
        // para que haya pedidos en curso (borrador, confirmados, despachados).
        var createdDates = Enumerable.Range(0, seed.OrderCount)
            .Select(_ => random.NextDouble() < 0.25
                ? now.AddMinutes(-random.Next(30, 3 * 24 * 60))
                : now.AddMinutes(-random.Next(3 * 24 * 60, 60 * 24 * 60)))
            .OrderBy(d => d)
            .ToList();

        var sequence = 0L;
        foreach (var createdAt in createdDates)
        {
            var customer = seed.Customers[random.Next(seed.Customers.Length)];
            var order = new Order
            {
                TenantId = tenant.Id,
                OrderNumber = OrderNumberGenerator.Format(sequence + 1),
                CreatedByUserId = creators[random.Next(creators.Count)].Id,
                CustomerName = customer.Name,
                CustomerEmail = customer.Email,
                CreatedAt = createdAt
            };

            var lineCount = random.Next(1, 4);
            foreach (var (productSeed, product) in sellable.OrderBy(_ => random.Next()).Take(lineCount))
            {
                var quantity = random.Next(1, productSeed.MaxPerOrder + 1);
                if (product.Inventory!.QuantityAvailable >= quantity)
                    order.AddLine(product, quantity);
            }

            if (order.Items.Count == 0)
                continue; // sin stock suficiente para ninguna línea: no se emite número

            foreach (var item in order.Items)
                item.CreatedAt = createdAt;

            AdvanceLifecycle(order, random, now);

            db.Orders.Add(order);
            sequence++;
        }

        tenant.OrderSequence = sequence;
    }

    /// <summary>
    /// Inventario con su saldo inicial en el kardex, fechado al alta del tenant: junto con los
    /// despachos (que Ship registra con su fecha) da 90 días de historia de stock exacta.
    /// </summary>
    private static InventoryItem OpenInventory(Guid tenantId, ProductSeed seed, DateTime since)
    {
        var inventory = new InventoryItem { TenantId = tenantId, CreatedAt = since };
        inventory.SetReorderPoint(seed.ReorderPoint);
        inventory.RegisterOpeningStock(seed.Stock, since);

        foreach (var movement in inventory.Movements)
            movement.CreatedAt = since;

        return inventory;
    }

    /// <summary>
    /// Avanza el pedido por su ciclo de vida con tiempos realistas, sin pasar de "ahora":
    /// los pedidos antiguos terminan entregados y los recientes siguen en curso.
    /// </summary>
    private static void AdvanceLifecycle(Order order, Random random, DateTime now)
    {
        if (random.NextDouble() < 0.10)
        {
            var cancelledAt = order.CreatedAt.AddHours(random.Next(1, 48));
            if (cancelledAt <= now)
                order.Cancel(cancelledAt, CancellationReasons[random.Next(CancellationReasons.Length)]);
            return;
        }

        var confirmedAt = order.CreatedAt.AddHours(random.Next(1, 24));
        if (confirmedAt > now) return;
        order.Confirm(confirmedAt);

        var shippedAt = confirmedAt.AddHours(random.Next(12, 72));
        if (shippedAt > now) return;
        order.Ship(shippedAt);

        var deliveredAt = shippedAt.AddHours(random.Next(24, 120));
        if (deliveredAt > now) return;
        order.Deliver(deliveredAt);
    }
}
