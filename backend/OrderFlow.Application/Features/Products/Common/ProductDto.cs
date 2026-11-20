using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OrderFlow.Application.Features.Products.Common;

public record ProductDto(
    Guid Id,
    string Sku,
    string Name,
    string? Description,
    decimal UnitPrice,
    bool IsActive,
    int QuantityOnHand,
    int QuantityReserved,
    int QuantityAvailable
    );
