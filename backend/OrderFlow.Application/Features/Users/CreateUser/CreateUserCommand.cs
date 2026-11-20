using FluentValidation;
using MediatR;
using OrderFlow.Application.Features.Users.Common;
using OrderFlow.Domain.Entities;

namespace OrderFlow.Application.Features.Users.CreateUser;

/// <summary>Un Admin agrega un usuario a su propio tenant.</summary>
public record CreateUserCommand(
    string Email,
    string FullName,
    UserRole Role,
    string Password) : IRequest<UserDto>;

public class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(320);
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Role).IsInEnum();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
    }
}
