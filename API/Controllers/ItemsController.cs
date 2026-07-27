namespace BackBase.API.Controllers;

using BackBase.API.DTOs;
using BackBase.API.Extensions;
using BackBase.API.Mappings;
using BackBase.Application.Commands.DeleteItem;
using BackBase.Application.Commands.EquipItem;
using BackBase.Application.Commands.UnequipItem;
using BackBase.Application.Constants;
using BackBase.Application.Queries.GetGeneratedItem;
using BackBase.Application.Queries.GetItemById;
using BackBase.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/items")]
[Tags("Items")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public sealed class ItemsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ItemsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [Authorize]
    [HttpGet("generated")]
    [ProducesResponseType(typeof(GeneratedItemResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GeneratedItemResponseDto>> GetGeneratedItem(
        [FromQuery] CharacterClass characterClass,
        [FromQuery] ItemRarity rarity,
        [FromQuery] ItemSlot slot,
        [FromQuery] int? level,
        CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();
        var result = await _mediator.Send(new GetGeneratedItemQuery(userId, characterClass, rarity, slot, level), cancellationToken);
        return Ok(GeneratedItemResponseDto.FromOutput(result));
    }

    [Authorize]
    [HttpGet("{itemId:guid}")]
    [ProducesResponseType(typeof(ItemResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ItemResponseDto>> GetItemById(Guid itemId, CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);

        var query = new GetItemByIdQuery(itemId, userId, isAdmin);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result.ToItemResponseDto());
    }

    [Authorize]
    [HttpDelete("{itemId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteItem(Guid itemId, CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();
        await _mediator.Send(new DeleteItemCommand(userId, itemId), cancellationToken);
        return NoContent();
    }

    [Authorize]
    [HttpPatch("{itemId:guid}/equip")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> EquipItem(Guid itemId, CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();
        await _mediator.Send(new EquipItemCommand(userId, itemId), cancellationToken);
        return NoContent();
    }

    [Authorize]
    [HttpPatch("{itemId:guid}/unequip")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UnequipItem(Guid itemId, CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();
        await _mediator.Send(new UnequipItemCommand(userId, itemId), cancellationToken);
        return NoContent();
    }
}
