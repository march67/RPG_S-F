namespace BackBase.API.Controllers;

using BackBase.API.DTOs;
using BackBase.API.Extensions;
using BackBase.API.Mappings;
using BackBase.Application.Commands.CreateGuild;
using BackBase.Application.Commands.InviteGuildMember;
using BackBase.Application.Commands.KickGuildMember;
using BackBase.Application.Commands.LeaveGuild;
using BackBase.Application.Commands.TransferChief;
using BackBase.Application.Queries.GetGuildById;
using BackBase.Application.Queries.GetMyGuild;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/guilds")]
[Authorize]
[Tags("Guilds")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public sealed class GuildsController : ControllerBase
{
    private readonly IMediator _mediator;

    public GuildsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    [ProducesResponseType(typeof(GuildResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<GuildResponseDto>> CreateGuild(
        [FromBody] CreateGuildRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();

        var command = new CreateGuildCommand(userId, request.Name, request.Description);
        var result = await _mediator.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetGuildById), new { id = result.Id }, result.ToGuildResponseDto());
    }

    [HttpGet("mine")]
    [ProducesResponseType(typeof(GuildResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GuildResponseDto>> GetMyGuild(CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();

        var query = new GetMyGuildQuery(userId);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result.ToGuildResponseDto());
    }

    [HttpGet("{id:guid}", Name = nameof(GetGuildById))]
    [ProducesResponseType(typeof(GuildResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GuildResponseDto>> GetGuildById(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetGuildByIdQuery(id);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result.ToGuildResponseDto());
    }

    [HttpPost("{guildId:guid}/members")]
    [ProducesResponseType(typeof(GuildMemberResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<GuildMemberResponseDto>> InviteGuildMember(
        Guid guildId,
        [FromBody] InviteGuildMemberRequestDto request,
        CancellationToken cancellationToken)
    {
        var callerUserId = User.RequireUserId();

        var command = new InviteGuildMemberCommand(callerUserId, guildId, request.Pseudo);
        var result = await _mediator.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetGuildById), new { id = guildId }, result.ToGuildMemberResponseDto());
    }

    [HttpDelete("{guildId:guid}/members/{userId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> KickGuildMember(
        Guid guildId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var callerUserId = User.RequireUserId();

        var command = new KickGuildMemberCommand(callerUserId, guildId, userId);
        await _mediator.Send(command, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{guildId:guid}/members/me")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> LeaveGuild(Guid guildId, CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();

        var command = new LeaveGuildCommand(userId, guildId);
        await _mediator.Send(command, cancellationToken);
        return NoContent();
    }

    [HttpPut("{guildId:guid}/chief")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> TransferChief(
        Guid guildId,
        [FromBody] TransferChiefRequestDto request,
        CancellationToken cancellationToken)
    {
        var callerUserId = User.RequireUserId();

        var command = new TransferChiefCommand(callerUserId, guildId, request.UserId);
        await _mediator.Send(command, cancellationToken);
        return NoContent();
    }
}
