namespace OrderFlow.Application.Common.Interfaces;

/// <summary>
/// Marca un comando que debe ejecutarse completo dentro de una transacción de base
/// de datos (ver TransactionBehavior). Solo hace falta cuando el handler ejecuta más
/// de una sentencia que debe ser atómica; un único SaveChanges ya es transaccional.
/// </summary>
public interface ITransactionalRequest
{
}
