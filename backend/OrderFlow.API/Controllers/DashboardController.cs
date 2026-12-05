using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderFlow.Application.Features.Dashboard.GetDashboard;

namespace OrderFlow.API.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize]   // lectura: cualquier usuario autenticado, incluido el rol Viewer
public class DashboardController : ControllerBase
{
    private readonly ISender _sender;

    public DashboardController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    public async Task<ActionResult<DashboardDto>> GetDashboard(CancellationToken ct)
        => Ok(await _sender.Send(new GetDashboardQuery(), ct));
}
