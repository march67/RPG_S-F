namespace BackBase.API.Controllers;

using BackBase.API.DTOs;
using BackBase.API.Extensions;
using BackBase.Application.Commands.CompleteQuest;
using BackBase.Application.Commands.RerollQuest;
using BackBase.Application.Queries.GetGeneratedQuests;
using BackBase.Application.Queries.GetMyQuests;
using BackBase.Domain.Constants;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/quests")]
[Tags("Quests")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public sealed class QuestController : ControllerBase
{
    private readonly IMediator _mediator;

    public QuestController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [Authorize]
    [HttpGet("generated")]
    [ProducesResponseType(typeof(IReadOnlyList<GeneratedQuestResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<GeneratedQuestResponseDto>>> GetGeneratedQuests(
        [FromQuery] int count = QuestRewardConstants.DefaultQuestsPerRequest,
        CancellationToken cancellationToken = default)
    {
        var userId = User.RequireUserId();
        var result = await _mediator.Send(new GetGeneratedQuestsQuery(userId, count), cancellationToken);
        return Ok(result.Select(GeneratedQuestResponseDto.FromOutput).ToList());
    }

    [Authorize]
    [HttpGet]
    [ProducesResponseType(typeof(MyQuestsResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MyQuestsResponseDto>> GetMyQuests(
        CancellationToken cancellationToken = default)
    {
        var userId = User.RequireUserId();
        var result = await _mediator.Send(new GetMyQuestsQuery(userId), cancellationToken);
        return Ok(MyQuestsResponseDto.FromOutput(result));
    }

    [Authorize]
    [HttpPost("{questId:guid}/completion")]
    [ProducesResponseType(typeof(QuestCompletionResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<QuestCompletionResponseDto>> CompleteQuest(
        Guid questId,
        CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();
        var result = await _mediator.Send(new CompleteQuestCommand(userId, questId), cancellationToken);
        return Ok(QuestCompletionResponseDto.FromOutput(result));
    }

    [Authorize]
    [HttpPost("{questId:guid}/reroll")]
    [ProducesResponseType(typeof(QuestRerollResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<QuestRerollResponseDto>> RerollQuest(
        Guid questId,
        CancellationToken cancellationToken)
    {
        var userId = User.RequireUserId();
        var result = await _mediator.Send(new RerollQuestCommand(userId, questId), cancellationToken);
        return Ok(QuestRerollResponseDto.FromOutput(result));
    }
}
