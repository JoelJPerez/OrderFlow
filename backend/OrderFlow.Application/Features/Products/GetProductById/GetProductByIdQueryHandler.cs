using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Common.Exceptions;
using OrderFlow.Application.Common.Interfaces;
using OrderFlow.Application.Features.Products.Common;

namespace OrderFlow.Application.Features.Products.GetProductById;

public class GetProductByIdQueryHandler : IRequestHandler<GetProductByIdQuery, ProductDto>
{
    private readonly IAppDbContext _db;

    public GetProductByIdQueryHandler(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<ProductDto> Handle(
        GetProductByIdQuery request, CancellationToken cancellationToken)
    {
        var dto = await _db.Products
            .AsNoTracking()
            .Where(p => p.Id == request.Id)
            .Select(ProductProjections.ToDto)
            .FirstOrDefaultAsync(cancellationToken);

        return dto ?? throw new NotFoundException("Producto", request.Id);
    }
}
