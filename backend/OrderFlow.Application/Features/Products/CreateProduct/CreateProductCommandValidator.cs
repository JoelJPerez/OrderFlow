using FluentValidation;

namespace OrderFlow.Application.Features.Products.CreateProduct;

public class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(x => x.Sku)
            .NotEmpty().MaximumLength(64)
            .Matches("^[A-Za-z0-9-_]+$")
            .WithMessage("El SKU solo puede contener letras, números, guiones y guiones bajos.");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.InitialStock).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ReorderPoint).InclusiveBetween(0, 1_000_000);
    }
}
