namespace BackBase.Application.Commands.StartTestGeneratedEnemyCombat;

using BackBase.Application.DTOs.Output;
using BackBase.Domain.Enums;
using MediatR;

public sealed record StartTestGeneratedEnemyCombatCommand(Guid UserId, QuestRank Rank, int Level) : IRequest<CombatOutput>;
