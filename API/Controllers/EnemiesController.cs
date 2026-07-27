namespace BackBase.API.Controllers;

using BackBase.API.DTOs;
using BackBase.API.Extensions;
using BackBase.Application.Queries.GetAllEnemies;
using BackBase.Application.Queries.GetEnemyById;
using BackBase.Application.Queries.GetGeneratedEnemy;
using BackBase.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/enemies")]
[Tags("Enemies")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public sealed class EnemiesController : ControllerBase
{
    private readonly IMediator _mediator;

    public EnemiesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [Authorize]
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<EnemyResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<EnemyResponseDto>>> GetEnemies(CancellationToken cancellationToken)
    {
        var query = new GetAllEnemiesQuery();
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result.Select(EnemyResponseDto.FromOutput).ToList().AsReadOnly());
    }

    [Authorize]
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(EnemyResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EnemyResponseDto>> GetEnemyById(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetEnemyByIdQuery(id);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(EnemyResponseDto.FromOutput(result));
    }

    [Authorize]
    [HttpGet("generated")]
    [ProducesResponseType(typeof(GeneratedEnemyResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GeneratedEnemyResponseDto>> GetGeneratedEnemy(
        [FromQuery] QuestRank rank,
        [FromQuery] int? level,
        CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();
        var result = await _mediator.Send(new GetGeneratedEnemyQuery(userId, rank, level), cancellationToken);
        return Ok(GeneratedEnemyResponseDto.FromOutput(result));
    }
}
