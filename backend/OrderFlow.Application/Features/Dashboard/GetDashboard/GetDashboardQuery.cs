using MediatR;

namespace OrderFlow.Application.Features.Dashboard.GetDashboard;

/// <summary>
/// KPIs del dashboard: pedidos por estado, ventas del mes actual y del anterior, ventas
/// diarias de los últimos 30 días y productos en stock bajo. Los meses son calendario UTC,
/// igual que los filtros de fecha del listado de pedidos.
/// </summary>
public record GetDashboardQuery : IRequest<DashboardDto>;
