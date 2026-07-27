namespace BackBase.API.Controllers;

using BackBase.API.Authorization;
using BackBase.API.DTOs;
using BackBase.API.Extensions;
using BackBase.API.Mappings;
using BackBase.Application.Commands.DeletePlayer;
using BackBase.Application.Constants;
using BackBase.Application.Enums;
using BackBase.Application.Queries.GetAdminPlayers;
using BackBase.Application.Queries.GetCombatBalanceReport;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/admin")]
[Tags("Admin")]
[MinimumRole(RoleLevel.Admin)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public sealed class AdminController : ControllerBase
{
    private readonly IMediator _mediator;

    public AdminController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("players")]
    [ProducesResponseType(typeof(PagedResponseDto<AdminPlayerResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResponseDto<AdminPlayerResponseDto>>> GetPlayers(
        [FromQuery] int page = PaginationConstants.DefaultPage,
        [FromQuery] int pageSize = PaginationConstants.DefaultPageSize,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var query = new GetAdminPlayersQuery(page, pageSize, search);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result.ToPagedResponseDto());
    }

    [HttpDelete("players/{userId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeletePlayer(Guid userId, CancellationToken cancellationToken)
    {
        var callerUserId = User.RequireUserId();

        var command = new DeletePlayerCommand(callerUserId, userId);
        await _mediator.Send(command, cancellationToken);
        return NoContent();
    }

    [HttpGet("combat-balance")]
    [ProducesResponseType(typeof(CombatBalanceReportResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CombatBalanceReportResponseDto>> GetCombatBalance(
        [FromQuery] int[] levels,
        [FromQuery] int samples = CombatBalanceConstants.DefaultSamples,
        [FromQuery] int? seed = null,
        [FromQuery] QuestRank[]? ranks = null,
        CancellationToken cancellationToken = default)
    {
        var query = new GetCombatBalanceReportQuery(levels, samples, seed, ranks);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result.ToCombatBalanceReportResponseDto());
    }
}
