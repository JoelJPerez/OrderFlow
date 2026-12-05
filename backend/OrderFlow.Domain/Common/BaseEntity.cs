
namespace OrderFlow.Domain.Common;

public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Último INSERT o UPDATE (incluido el soft delete), asignado por la persistencia. Es la
    /// marca que usa el sync incremental hacia reporting: CreatedAt no sirve porque se fija
    /// al construir el objeto (y el seed la lleva al pasado) y UpdatedAt es nulo al insertar.
    /// </summary>
    public DateTime ChangedAt { get; set; }
    public bool IsDeleted { get; set; }
}
