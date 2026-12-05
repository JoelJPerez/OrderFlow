using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderFlow.Application.Features.Analytics.Common;
using OrderFlow.Application.Features.Analytics.GetFulfillment;
using OrderFlow.Application.Features.Analytics.GetInventoryTurnover;
using OrderFlow.Application.Features.Analytics.GetReportingStatus;
using OrderFlow.Application.Features.Analytics.GetSalesByPeriod;
using OrderFlow.Application.Features.Analytics.GetTopProducts;

namespace OrderFlow.API.Controllers;

/// <summary>
/// Reportes sobre el almacén de SQL Server. from/to son días UTC inclusivos (por defecto,
/// los últimos 90 días). Los datos llegan por el sync, así que son eventualmente consistentes.
/// </summary>
[ApiController]
[Route("api/analytics")]
[Authorize]   // lectura: cualquier usuario autenticado, incluido el rol Viewer
public class AnalyticsController : ControllerBase
{
    private readonly ISender _sender;

    public AnalyticsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet("sales")]
    public async Task<ActionResult<SalesReportDto>> GetSales(
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to,
        [FromQuery] Granularity granularity = Granularity.Day, CancellationToken ct = default)
        => Ok(await _sender.Send(new GetSalesByPeriodQuery(from, to, granularity), ct));

    [HttpGet("top-products")]
    public async Task<ActionResult<TopProductsReportDto>> GetTopProducts(
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, [FromQuery] int limit = 10,
        [FromQuery] TopProductsSort sortBy = TopProductsSort.Revenue, CancellationToken ct = default)
        => Ok(await _sender.Send(new GetTopProductsQuery(from, to, limit, sortBy), ct));

    [HttpGet("fulfillment")]
    public async Task<ActionResult<FulfillmentReportDto>> GetFulfillment(
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to,
        [FromQuery] Granularity granularity = Granularity.Week, CancellationToken ct = default)
        => Ok(await _sender.Send(new GetFulfillmentQuery(from, to, granularity), ct));

    [HttpGet("inventory-turnover")]
    public async Task<ActionResult<InventoryTurnoverReportDto>> GetInventoryTurnover(
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct = default)
        => Ok(await _sender.Send(new GetInventoryTurnoverQuery(from, to), ct));

    [HttpGet("status")]
    public async Task<ActionResult<ReportingStatusDto>> GetStatus(CancellationToken ct)
        => Ok(await _sender.Send(new GetReportingStatusQuery(), ct));
}
