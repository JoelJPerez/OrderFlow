using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Common.Exceptions;
using OrderFlow.Application.Common.Interfaces;
using OrderFlow.Application.Features.Users.Common;
using OrderFlow.Domain.Entities;

namespace OrderFlow.Application.Features.Users.CreateUser;

public class CreateUserCommandHandler : IRequestHandler<CreateUserCommand, UserDto>
{
    private readonly IAppDbContext _db;

    public CreateUserCommandHandler(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<UserDto> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        // El login identifica al usuario solo por email, así que debe ser único entre
        // TODOS los tenants: IgnoreQueryFilters (y el soft delete se filtra a mano).
        var emailTaken = await _db.Users
            .IgnoreQueryFilters()
            .AnyAsync(u => u.Email == email && !u.IsDeleted, cancellationToken);

        if (emailTaken)
            throw new ConflictException($"El email '{email}' ya está registrado.");

        // Sin TenantId explícito: SaveChanges lo asigna desde el token del Admin
        var user = new User
        {
            Email = email,
            FullName = request.FullName.Trim(),
            Role = request.Role,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password)
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync(cancellationToken);

        return new UserDto(user.Id, user.Email, user.FullName, user.Role, user.CreatedAt);
    }
}
