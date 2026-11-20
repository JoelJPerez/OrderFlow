using Microsoft.AspNetCore.Authorization;
using OrderFlow.Domain.Entities;

namespace OrderFlow.API.Authorization;

/// <summary>
/// Políticas por capacidad (no por rol suelto en cada endpoint): si mañana un rol
/// nuevo puede gestionar inventario, se cambia aquí y no en cada controller.
/// Las lecturas solo requieren estar autenticado (incluye el rol Viewer).
/// </summary>
public static class Policies
{
    public const string ManageCatalog = nameof(ManageCatalog);       // crear, editar y eliminar productos
    public const string ManageInventory = nameof(ManageInventory);   // ajustes de stock
    public const string ManageOrders = nameof(ManageOrders);         // crear pedidos y cambiar su estado
    public const string ManageUsers = nameof(ManageUsers);           // usuarios del tenant

    public static AuthorizationBuilder AddOrderFlowPolicies(this AuthorizationBuilder builder) => builder
        .AddPolicy(ManageCatalog, p => p.RequireRole(nameof(UserRole.Admin)))
        .AddPolicy(ManageInventory, p => p.RequireRole(nameof(UserRole.Admin), nameof(UserRole.Operator)))
        .AddPolicy(ManageOrders, p => p.RequireRole(nameof(UserRole.Admin), nameof(UserRole.Operator)))
        .AddPolicy(ManageUsers, p => p.RequireRole(nameof(UserRole.Admin)));
}
