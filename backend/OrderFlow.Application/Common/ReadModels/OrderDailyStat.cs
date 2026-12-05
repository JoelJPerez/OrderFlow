using OrderFlow.Domain.Common;
using OrderFlow.Domain.Entities;

namespace OrderFlow.Application.Common.ReadModels;

/// <summary>
/// Fila de la vista SQL "OrderDailyStats": pedidos agregados por tenant, día (UTC) y estado.
/// Es el modelo de lectura del dashboard (lado de consultas del CQRS): solo se consulta.
/// Implementa ITenantScoped para heredar el filtro de tenant de AppDbContext, así que los
/// handlers lo usan igual que a cualquier entidad, sin filtrar por TenantId.
/// </summary>
public class OrderDailyStat : ITenantScoped
{
    public Guid TenantId { get; set; }
    public DateOnly Day { get; set; }
    public OrderStatus Status { get; set; }
    public int OrderCount { get; set; }
    public decimal TotalAmount { get; set; }
}
