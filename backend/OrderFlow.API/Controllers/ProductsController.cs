using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderFlow.API.Authorization;
using OrderFlow.Application.Common.Models;
using OrderFlow.Application.Features.Products.AdjustStock;
using OrderFlow.Application.Features.Products.Common;
using OrderFlow.Application.Features.Products.CreateProduct;
using OrderFlow.Application.Features.Products.DeleteProduct;
using OrderFlow.Application.Features.Products.GetProductById;
using OrderFlow.Application.Features.Products.GetProducts;
using OrderFlow.Application.Features.Products.UpdateProduct;

namespace OrderFlow.API.Controllers;

[ApiController]
[Route("api/products")]
[Authorize]   // ← lecturas: cualquier usuario autenticado; escrituras: según la política
public class ProductsController : ControllerBase
{
    private readonly ISender _sender;

    public ProductsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<ProductDto>>> GetProducts(
        [FromQuery] string? search,
        [FromQuery] bool includeInactive = false,
        [FromQuery] bool lowStockOnly = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => Ok(await _sender.Send(
            new GetProductsQuery(search, includeInactive, lowStockOnly, page, pageSize), ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductDto>> GetProductById(Guid id, CancellationToken ct)
        => Ok(await _sender.Send(new GetProductByIdQuery(id), ct));

    [HttpPost]
    [Authorize(Policy = Policies.ManageCatalog)]
    public async Task<ActionResult<ProductDto>> CreateProduct(
        CreateProductCommand command, CancellationToken ct)
    {
        var product = await _sender.Send(command, ct);
        return CreatedAtAction(nameof(GetProductById), new { id = product.Id }, product);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Policies.ManageCatalog)]
    public async Task<ActionResult<ProductDto>> UpdateProduct(
        Guid id, UpdateProductRequest request, CancellationToken ct)
        => Ok(await _sender.Send(
            new UpdateProductCommand(id, request.Name, request.Description,
                request.UnitPrice, request.IsActive, request.ReorderPoint), ct));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Policies.ManageCatalog)]
    public async Task<IActionResult> DeleteProduct(Guid id, CancellationToken ct)
    {
        await _sender.Send(new DeleteProductCommand(id), ct);
        return NoContent();
    }

    /// <summary>Ajuste de stock: positivo = entrada de mercancía, negativo = merma.</summary>
    [HttpPost("{id:guid}/stock-adjustments")]
    [Authorize(Policy = Policies.ManageInventory)]
    public async Task<ActionResult<ProductDto>> AdjustStock(
        Guid id, StockAdjustmentRequest request, CancellationToken ct)
        => Ok(await _sender.Send(new AdjustStockCommand(id, request.QuantityChange), ct));
}

public record UpdateProductRequest(
    string Name, string? Description, decimal UnitPrice, bool IsActive, int ReorderPoint);

public record StockAdjustmentRequest(int QuantityChange);
