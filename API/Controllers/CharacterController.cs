namespace BackBase.API.Controllers;

using BackBase.API.DTOs;
using BackBase.API.Extensions;
using BackBase.API.Mappings;
using BackBase.Application.Commands.CreateCharacter;
using BackBase.Application.Commands.UpgradeAttribute;
using BackBase.Application.Constants;
using BackBase.Application.Queries.CheckCharacterNameAvailability;
using BackBase.Application.Queries.GetCharacterById;
using BackBase.Application.Queries.GetCharacterInventory;
using BackBase.Application.Queries.GetMyCharacter;
using BackBase.Application.Queries.GetUpgradeCosts;
using BackBase.Application.Services;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/characters")]
[Tags("Characters")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public sealed class CharacterController : ControllerBase
{
    private readonly IMediator _mediator;

    public CharacterController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [Authorize]
    [HttpGet("classes")]
    [ProducesResponseType(typeof(IReadOnlyList<CharacterClassResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<IReadOnlyList<CharacterClassResponseDto>> GetClasses()
    {
        var classes = CharacterClassCatalog.GetAll()
            .Select(CharacterClassResponseDto.FromOutput)
            .ToList()
            .AsReadOnly();
        return Ok(classes);
    }

    [Authorize]
    [HttpPost]
    [ProducesResponseType(typeof(CharacterResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CharacterResponseDto>> CreateCharacter([FromBody] CreateCharacterRequestDto request, CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();

        var command = new CreateCharacterCommand(userId, request.Name, request.Class);
        var result = await _mediator.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetCharacterById), new { id = result.Id }, CharacterResponseDto.FromOutput(result));
    }

    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(typeof(CharacterResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CharacterResponseDto>> GetMyCharacter(CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();

        var query = new GetMyCharacterQuery(userId);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(CharacterResponseDto.FromOutput(result));
    }

    /// <summary>
    /// Checks whether a character name is currently available.
    /// </summary>
    /// <remarks>
    /// The result is a point-in-time hint for live form validation only.
    /// Because of a time-of-check/time-of-use (TOCTOU) gap, a name reported as
    /// available here may be taken by another user before submission.
    /// POST /api/characters remains authoritative and may still return 409 Conflict.
    /// </remarks>
    [Authorize]
    [HttpGet("name-availability")]
    [ProducesResponseType(typeof(CharacterNameAvailabilityResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CharacterNameAvailabilityResponseDto>> CheckNameAvailability(
        [FromQuery] string name, CancellationToken cancellationToken)
    {
        var query = new CheckCharacterNameAvailabilityQuery(name);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(CharacterNameAvailabilityResponseDto.FromOutput(result));
    }

    [Authorize]
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CharacterResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CharacterResponseDto>> GetCharacterById(Guid id, CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();

        var query = new GetCharacterByIdQuery(id, userId);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(CharacterResponseDto.FromOutput(result));
    }

    [Authorize]
    [HttpGet("me/upgrade-costs")]
    [ProducesResponseType(typeof(UpgradeCostsResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UpgradeCostsResponseDto>> GetMyUpgradeCosts(CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();

        var query = new GetUpgradeCostsQuery(userId);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(UpgradeCostsResponseDto.FromOutput(result));
    }

    /// <summary>
    /// Spends gold to upgrade one of the character's stats by one level.
    /// </summary>
    /// <remarks>
    /// Accepted values for <c>attribute</c>: <c>Strength</c>, <c>Agility</c>, <c>Intelligence</c>, <c>CritChance</c>.
    /// </remarks>
    [Authorize]
    [HttpPost("me/attribute-upgrades")]
    [ProducesResponseType(typeof(CharacterResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CharacterResponseDto>> UpgradeAttribute(
        [FromBody] UpgradeAttributeRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();

        var command = new UpgradeAttributeCommand(userId, request.Attribute);
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(CharacterResponseDto.FromOutput(result));
    }

    // Inventory is hard-capped at ItemConstants.MaxUnequippedItems (16) items — no pagination envelope required.
    [Authorize]
    [HttpGet("{characterId:guid}/inventory")]
    [ProducesResponseType(typeof(IReadOnlyList<ItemResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ItemResponseDto>>> GetInventory(
        Guid characterId,
        [FromQuery] bool? equippedOnly,
        CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);

        var query = new GetCharacterInventoryQuery(characterId, userId, isAdmin, equippedOnly);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result.Select(i => i.ToItemResponseDto()).ToList());
    }
}
