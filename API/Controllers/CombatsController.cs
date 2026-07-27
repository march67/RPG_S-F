namespace BackBase.API.Controllers;

using BackBase.API.Authorization;
using BackBase.API.DTOs;
using BackBase.API.Extensions;
using BackBase.API.Mappings;
using BackBase.Application.Commands.StartPveCombat;
using BackBase.Application.Commands.StartPvpCombat;
using BackBase.Application.Commands.StartSimulationCombat;
using BackBase.Application.Constants;
using BackBase.Application.Enums;
using BackBase.Application.Queries.GetCombatLogById;
using BackBase.Application.Queries.GetCombatLogs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/combats")]
[Tags("Combats")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public sealed class CombatsController : ControllerBase
{
    private readonly IMediator _mediator;

    public CombatsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [Authorize]
    [HttpPost("pve")]
    [ProducesResponseType(typeof(CombatResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CombatResponseDto>> StartPveCombat(
        [FromBody] StartPveCombatRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();
        var command = new StartPveCombatCommand(userId, request.EnemyId);
        var result = await _mediator.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetCombatLog), new { id = result.CombatLogId }, CombatResponseDto.FromOutput(result));
    }

    [Authorize]
    [HttpPost("pvp")]
    [ProducesResponseType(typeof(CombatResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CombatResponseDto>> StartPvpCombat(
        [FromBody] StartPvpCombatRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();
        var command = new StartPvpCombatCommand(userId, request.OpponentCharacterId);
        var result = await _mediator.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetCombatLog), new { id = result.CombatLogId }, CombatResponseDto.FromOutput(result));
    }

    [Authorize]
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CombatLogDetailResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CombatLogDetailResponseDto>> GetCombatLog(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();
        var query = new GetCombatLogByIdQuery(id, userId);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(CombatLogDetailResponseDto.FromOutput(result));
    }

    [Authorize]
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponseDto<CombatLogResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResponseDto<CombatLogResponseDto>>> GetCombatLogs(
        [FromQuery] int page = PaginationConstants.DefaultPage,
        [FromQuery] int pageSize = PaginationConstants.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var userId = User.RequireUserId();
        var query = new GetCombatLogsQuery(userId, page, pageSize);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result.ToPagedResponseDto());
    }

    [MinimumRole(RoleLevel.Admin)]
    [HttpPost("simulations")]
    [ProducesResponseType(typeof(CombatResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CombatResponseDto>> StartSimulationCombat(
        [FromBody] StartSimulationCombatRequestDto request,
        CancellationToken cancellationToken)
    {
        var command = new StartSimulationCombatCommand(request.AttackerEnemyId, request.DefenderEnemyId);
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(CombatResponseDto.FromOutput(result));
    }
}
