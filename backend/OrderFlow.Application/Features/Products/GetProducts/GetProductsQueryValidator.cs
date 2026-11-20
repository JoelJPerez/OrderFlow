using FluentValidation;
using OrderFlow.Application.Common.Models;

namespace OrderFlow.Application.Features.Products.GetProducts;

public class GetProductsQueryValidator : AbstractValidator<GetProductsQuery>
{
    public GetProductsQueryValidator()
    {
        this.AddPagingRules(x => x.Page, x => x.PageSize);
        RuleFor(x => x.Search).MaximumLength(100);
    }
}
