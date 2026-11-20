using OrderFlow.Domain.Common;

namespace OrderFlow.Domain.Entities;

public class Tenant : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty; // identificador URL-friendly
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Último número de pedido emitido para este tenant. Se incrementa con un UPDATE
    /// atómico dentro de la transacción del pedido: numeración consecutiva y sin huecos.
    /// </summary>
    public long OrderSequence { get; set; }

    public ICollection<User> Users { get; set; } = new List<User>();
}