using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Common.Exceptions;
using OrderFlow.Application.Common.Interfaces;

namespace OrderFlow.Application.Features.Orders.Common;

public interface IOrderNumberGenerator
{
    Task<string> NextAsync(CancellationToken cancellationToken);
}

/// <summary>
/// Numeración de pedidos consecutiva y sin huecos por tenant (ORD-000001, ORD-000002...).
/// </summary>
public class OrderNumberGenerator : IOrderNumberGenerator
{
    private readonly IAppDbContext _db;
    private readonly ITenantProvider _tenantProvider;

    public OrderNumberGenerator(IAppDbContext db, ITenantProvider tenantProvider)
    {
        _db = db;
        _tenantProvider = tenantProvider;
    }

    public static string Format(long sequence) => $"ORD-{sequence:D6}";

    public async Task<string> NextAsync(CancellationToken cancellationToken)
    {
        if (_db.Database.CurrentTransaction is null)
            throw new InvalidOperationException(
                "La numeración de pedidos requiere una transacción activa: marca el comando con ITransactionalRequest.");

        var tenantId = _tenantProvider.TenantId
            ?? throw new UnauthorizedException("No hay un tenant en el contexto de la petición.");

        // UPDATE atómico: Postgres bloquea la fila del tenant hasta el COMMIT. Dos pedidos
        // simultáneos del mismo tenant se serializan aquí, y si la transacción hace rollback
        // el incremento también se revierte → sin números duplicados ni huecos.
        // Trade-off consciente: serializa la creación de pedidos dentro de un tenant, algo
        // razonable para volúmenes B2B (para alto volumen: SEQUENCE de Postgres, con huecos).
        var updated = await _db.Tenants
            .Where(t => t.Id == tenantId)
            .ExecuteUpdateAsync(
                s => s.SetProperty(t => t.OrderSequence, t => t.OrderSequence + 1),
                cancellationToken);

        if (updated == 0)
            throw new NotFoundException("Tenant", tenantId);

        var sequence = await _db.Tenants
            .Where(t => t.Id == tenantId)
            .Select(t => t.OrderSequence)
            .SingleAsync(cancellationToken);

        return Format(sequence);
    }
}
