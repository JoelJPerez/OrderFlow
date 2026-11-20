using OrderFlow.Domain.Entities;

namespace OrderFlow.Application.Features.Users.Common;

public record UserDto(
    Guid Id,
    string Email,
    string FullName,
    UserRole Role,
    DateTime CreatedAt);
