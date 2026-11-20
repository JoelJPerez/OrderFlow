using FluentValidation;

namespace OrderFlow.Application.Features.Orders.CreateOrder;

public class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public const int MaxLines = 50;

    public CreateOrderCommandValidator()
    {
        RuleFor(x => x.CustomerName).NotEmpty().MaximumLength(200);

        RuleFor(x => x.CustomerEmail)
            .EmailAddress()
            .MaximumLength(320)
            .When(x => !string.IsNullOrWhiteSpace(x.CustomerEmail));

        RuleFor(x => x.Lines)
            .NotEmpty()
            .WithMessage("El pedido debe tener al menos una línea.");

        RuleFor(x => x.Lines)
            .Must(lines => lines.Count <= MaxLines)
            .WithMessage($"Un pedido admite como máximo {MaxLines} líneas.")
            .Must(lines => lines.Select(l => l.ProductId).Distinct().Count() == lines.Count)
            .WithMessage("Cada producto solo puede aparecer una vez en el pedido.")
            .When(x => x.Lines is not null);

        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.ProductId).NotEmpty();
            line.RuleFor(l => l.Quantity).InclusiveBetween(1, 10_000);
        });
    }
}
