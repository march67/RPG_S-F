namespace BackBase.API.Controllers;

using BackBase.API.Authorization;
using BackBase.API.DTOs;
using BackBase.API.Extensions;
using BackBase.API.Mappings;
using BackBase.Application.Commands.GrantTestItem;
using BackBase.Application.Commands.SetTestGold;
using BackBase.Application.Commands.SetTestLevel;
using BackBase.Application.Commands.SetTestStats;
using BackBase.Application.Commands.StartTestGeneratedEnemyCombat;
using MediatR;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/test")]
[Tags("Test")]
[TesterAccess]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public sealed class TesterController : ControllerBase
{
    private readonly IMediator _mediator;

    public TesterController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("characters/{characterId:guid}/items")]
    [ProducesResponseType(typeof(ItemResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ItemResponseDto>> GrantTestItem(
        Guid characterId,
        [FromBody] TestGrantItemRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();

        var command = new GrantTestItemCommand(characterId, userId, request.Rarity, request.Slot);
        var item = await _mediator.Send(command, cancellationToken);
        var dto = item.ToItemResponseDto();

        return CreatedAtAction(
            nameof(ItemsController.GetItemById),
            "Items",
            new { itemId = dto.Id },
            dto);
    }

    [HttpPost("combats/generated-enemy")]
    [ProducesResponseType(typeof(CombatResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CombatResponseDto>> StartGeneratedEnemyCombat(
        [FromBody] StartTestGeneratedEnemyCombatRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();

        var command = new StartTestGeneratedEnemyCombatCommand(userId, request.Rank, request.Level);
        var result = await _mediator.Send(command, cancellationToken);

        return Ok(CombatResponseDto.FromOutput(result));
    }

    [HttpPost("characters/me/gold")]
    [ProducesResponseType(typeof(CharacterResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CharacterResponseDto>> SetGold(
        [FromBody] SetTestGoldRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();

        var result = await _mediator.Send(new SetTestGoldCommand(userId, request.Gold), cancellationToken);

        return Ok(CharacterResponseDto.FromOutput(result));
    }

    [HttpPost("characters/me/level")]
    [ProducesResponseType(typeof(CharacterResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CharacterResponseDto>> SetLevel(
        [FromBody] SetTestLevelRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();

        var result = await _mediator.Send(new SetTestLevelCommand(userId, request.Level), cancellationToken);

        return Ok(CharacterResponseDto.FromOutput(result));
    }

    [HttpPost("characters/me/stats")]
    [ProducesResponseType(typeof(CharacterResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CharacterResponseDto>> SetStats(
        [FromBody] SetTestStatsRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();

        var result = await _mediator.Send(
            new SetTestStatsCommand(userId, request.Strength, request.Agility, request.Intelligence, request.CritChance),
            cancellationToken);

        return Ok(CharacterResponseDto.FromOutput(result));
    }
}
