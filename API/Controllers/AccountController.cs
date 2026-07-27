namespace BackBase.API.Controllers;

using BackBase.API.Authorization;
using BackBase.API.DTOs;
using BackBase.API.Extensions;
using BackBase.Application.Commands.ChangePassword;
using BackBase.Application.Commands.DeactivateAccount;
using BackBase.Application.Commands.ReactivateAccount;
using BackBase.Application.Commands.UpdateProfile;
using BackBase.Application.Constants;
using BackBase.Application.Enums;
using BackBase.Application.Queries.GetMyProfile;
using BackBase.Application.Queries.GetUserProfile;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/account")]
[Tags("Account")]
public sealed class AccountController : ControllerBase
{
    private readonly IMediator _mediator;

    public AccountController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(typeof(UserProfileResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserProfileResponseDto>> GetMyProfile(CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();

        var query = new GetMyProfileQuery(userId);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(UserProfileResponseDto.FromOutput(result));
    }

    [Authorize]
    [HttpGet("{userId:guid}")]
    [ProducesResponseType(typeof(UserProfileResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserProfileResponseDto>> GetUserProfile(Guid userId, CancellationToken cancellationToken)
    {
        var requestingUserId = User.RequireUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);

        var query = new GetUserProfileQuery(userId, requestingUserId, isAdmin);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(UserProfileResponseDto.FromOutput(result));
    }

    [Authorize]
    [HttpPut("me")]
    [ProducesResponseType(typeof(UserProfileResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserProfileResponseDto>> UpdateProfile([FromBody] UpdateProfileRequestDto request, CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();

        var command = new UpdateProfileCommand(userId, request.AvatarUrl);
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(UserProfileResponseDto.FromOutput(result));
    }

    [Authorize]
    [HttpPost("me/change-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequestDto request, CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();

        var command = new ChangePasswordCommand(userId, request.CurrentPassword, request.NewPassword);
        await _mediator.Send(command, cancellationToken);
        return NoContent();
    }

    [Authorize]
    [HttpPost("me/deactivate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeactivateAccount(CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();

        var command = new DeactivateAccountCommand(userId);
        await _mediator.Send(command, cancellationToken);
        return NoContent();
    }

    [MinimumRole(RoleLevel.Admin)]
    [HttpPost("{userId:guid}/reactivate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ReactivateAccount(Guid userId, CancellationToken cancellationToken)
    {
        var command = new ReactivateAccountCommand(userId);
        await _mediator.Send(command, cancellationToken);
        return NoContent();
    }
}
