namespace BackBase.API.Controllers;

using BackBase.API.DTOs;
using BackBase.API.Extensions;
using BackBase.API.Mappings;
using BackBase.Application.Constants;
using BackBase.Application.Queries.GetLeaderboard;
using BackBase.Application.Queries.GetTopLeaderboard;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/leaderboard")]
[Tags("Leaderboard")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public sealed class LeaderboardController : ControllerBase
{
    private readonly IMediator _mediator;

    public LeaderboardController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [Authorize]
    [HttpGet]
    [ProducesResponseType(typeof(LeaderboardResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LeaderboardResponseDto>> GetLeaderboard(
        [FromQuery] int? window, CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();

        var query = new GetLeaderboardQuery(userId, window);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(LeaderboardResponseDto.FromOutput(result));
    }

    [Authorize]
    [HttpGet("top")]
    [ProducesResponseType(typeof(PagedResponseDto<LeaderboardTopEntryResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResponseDto<LeaderboardTopEntryResponseDto>>> GetTopLeaderboard(
        [FromQuery] int page = PaginationConstants.DefaultPage,
        [FromQuery] int pageSize = LeaderboardConstants.TopDefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var query = new GetTopLeaderboardQuery(page, pageSize);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result.ToPagedResponseDto());
    }
}
