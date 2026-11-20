using MediatR;
using OrderFlow.Application.Common.Interfaces;

namespace OrderFlow.Application.Common.Behaviors;

/// <summary>
/// Envuelve en una transacción los comandos marcados con ITransactionalRequest.
/// Se registra después de ValidationBehavior: una petición inválida nunca abre
/// transacción. Si el handler lanza una excepción, el dispose hace rollback.
/// </summary>
public class TransactionBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IAppDbContext _db;

    public TransactionBehavior(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        // Opt-in explícito, y sin anidar transacciones si ya hay una abierta
        if (request is not ITransactionalRequest || _db.Database.CurrentTransaction is not null)
            return await next();

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var response = await next();

        await transaction.CommitAsync(cancellationToken);
        return response;
    }
}
