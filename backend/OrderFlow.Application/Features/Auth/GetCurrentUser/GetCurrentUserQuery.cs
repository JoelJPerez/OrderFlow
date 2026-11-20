using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Common.Exceptions;
using OrderFlow.Application.Common.Interfaces;
using OrderFlow.Domain.Entities;

namespace OrderFlow.Application.Features.Auth.GetCurrentUser;

/// <summary>Perfil del usuario autenticado: el frontend lo usa para restaurar la sesión.</summary>
public record GetCurrentUserQuery : IRequest<CurrentUserDto>;

public record CurrentUserDto(
    Guid Id,
    string Email,
    string FullName,
    UserRole Role,
    Guid TenantId,
    string TenantName,
    string TenantSlug);

public class GetCurrentUserQueryHandler : IRequestHandler<GetCurrentUserQuery, CurrentUserDto>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public GetCurrentUserQueryHandler(IAppDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<CurrentUserDto> Handle(
        GetCurrentUserQuery request, CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId
            ?? throw new UnauthorizedException("No se pudo identificar al usuario de la petición.");

        // Token válido pero usuario eliminado o tenant desactivado → la sesión ya no sirve
        return await _db.Users
                   .AsNoTracking()
                   .Where(u => u.Id == userId && u.Tenant.IsActive)
                   .Select(u => new CurrentUserDto(
                       u.Id, u.Email, u.FullName, u.Role,
                       u.TenantId, u.Tenant.Name, u.Tenant.Slug))
                   .FirstOrDefaultAsync(cancellationToken)
               ?? throw new UnauthorizedException("El usuario ya no existe o su empresa está inactiva.");
    }
}
