namespace BackBase.Application.Commands.CompleteQuest;

using BackBase.Application.DTOs.Output;
using MediatR;

public sealed record CompleteQuestCommand(Guid UserId, Guid QuestId) : IRequest<CompleteQuestResult>;
