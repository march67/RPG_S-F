namespace BackBase.Application.Commands.RerollQuest;

using BackBase.Application.DTOs.Output;
using MediatR;

public sealed record RerollQuestCommand(Guid UserId, Guid QuestId) : IRequest<RerollQuestOutput>;
