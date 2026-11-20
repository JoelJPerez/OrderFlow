using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderFlow.API.Authorization;
using OrderFlow.Application.Features.Users.Common;
using OrderFlow.Application.Features.Users.CreateUser;
using OrderFlow.Application.Features.Users.GetUsers;

namespace OrderFlow.API.Controllers;

/// <summary>Usuarios del tenant del Admin autenticado (nunca de otro tenant).</summary>
[ApiController]
[Route("api/users")]
[Authorize(Policy = Policies.ManageUsers)]
public class UsersController : ControllerBase
{
    private readonly ISender _sender;

    public UsersController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UserDto>>> GetUsers(CancellationToken ct)
        => Ok(await _sender.Send(new GetUsersQuery(), ct));

    [HttpPost]
    public async Task<ActionResult<UserDto>> CreateUser(CreateUserCommand command, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await _sender.Send(command, ct));
}
