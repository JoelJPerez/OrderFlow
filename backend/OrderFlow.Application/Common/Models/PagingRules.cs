using FluentValidation;

namespace OrderFlow.Application.Common.Models;

public static class PagingRules
{
    public const int MaxPageSize = 100;

    /// <summary>Reglas comunes de paginación para cualquier query paginada.</summary>
    public static void AddPagingRules<T>(
        this AbstractValidator<T> validator, Func<T, int> page, Func<T, int> pageSize)
    {
        validator.RuleFor(x => page(x))
            .GreaterThanOrEqualTo(1)
            .OverridePropertyName("Page")
            .WithMessage("La página debe ser mayor o igual a 1.");

        validator.RuleFor(x => pageSize(x))
            .InclusiveBetween(1, MaxPageSize)
            .OverridePropertyName("PageSize")
            .WithMessage($"El tamaño de página debe estar entre 1 y {MaxPageSize}.");
    }
}
