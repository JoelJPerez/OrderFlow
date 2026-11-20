using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MediatR;

namespace OrderFlow.Application.Features.Products.DeleteProduct;

public record DeleteProductCommand(Guid Id) : IRequest;
