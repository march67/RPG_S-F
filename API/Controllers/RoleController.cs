namespace BackBase.API.Controllers;

using BackBase.API.Authorization;
using BackBase.API.DTOs;
using BackBase.API.Extensions;
using BackBase.Application.Commands.ChangeUserRole;
using BackBase.Application.Commands.GrantTesterRole;
using BackBase.Application.Commands.RevokeTesterRole;
using BackBase.Application.Queries.GetUserRole;
using BackBase.Application.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/roles")]
[Tags("Roles")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public sealed class RoleController : ControllerBase
{
    private readonly IMediator _mediator;

    public RoleController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [MinimumRole(RoleLevel.Admin)]
    [HttpPut("{userId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangeUserRole(Guid userId, [FromBody] ChangeUserRoleRequestDto request, CancellationToken cancellationToken)
    {
        var callerUserId = User.RequireUserId();

        var command = new ChangeUserRoleCommand(callerUserId, userId, request.Role);
        await _mediator.Send(command, cancellationToken);
        return NoContent();
    }

    [MinimumRole(RoleLevel.Admin)]
    [HttpGet("{userId:guid}")]
    [ProducesResponseType(typeof(UserRoleResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserRoleResponseDto>> GetUserRole(Guid userId, CancellationToken cancellationToken)
    {
        var query = new GetUserRoleQuery(userId);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(new UserRoleResponseDto(result.UserId, result.Role));
    }

    [MinimumRole(RoleLevel.SuperAdmin)]
    [HttpPut("{userId:guid}/tester")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GrantTesterRole(Guid userId, CancellationToken cancellationToken)
    {
        var command = new GrantTesterRoleCommand(User.RequireUserId(), userId);
        await _mediator.Send(command, cancellationToken);
        return NoContent();
    }

    [MinimumRole(RoleLevel.SuperAdmin)]
    [HttpDelete("{userId:guid}/tester")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RevokeTesterRole(Guid userId, CancellationToken cancellationToken)
    {
        var command = new RevokeTesterRoleCommand(User.RequireUserId(), userId);
        await _mediator.Send(command, cancellationToken);
        return NoContent();
    }
}
