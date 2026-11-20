namespace OrderFlow.Domain.Common;

/// <summary>
/// Violación de una regla de negocio: stock insuficiente, transición de estado
/// inválida, etc. La API la traduce a 422 Unprocessable Entity: la petición es
/// sintácticamente válida, pero el estado actual del negocio no la permite.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}
