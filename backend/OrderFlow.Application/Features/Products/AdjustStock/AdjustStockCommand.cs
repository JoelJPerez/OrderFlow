using FluentValidation;
using MediatR;
using OrderFlow.Application.Features.Products.Common;

namespace OrderFlow.Application.Features.Products.AdjustStock;

/// <summary>
/// Ajuste manual de existencias: positivo = entrada de mercancía, negativo = merma.
/// </summary>
public record AdjustStockCommand(Guid ProductId, int QuantityChange) : IRequest<ProductDto>;

public class AdjustStockCommandValidator : AbstractValidator<AdjustStockCommand>
{
    public AdjustStockCommandValidator()
    {
        RuleFor(x => x.QuantityChange)
            .NotEqual(0).WithMessage("El ajuste de stock no puede ser cero.")
            .InclusiveBetween(-100_000, 100_000);
    }
}
