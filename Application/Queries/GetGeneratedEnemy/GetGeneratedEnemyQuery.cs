using BackBase.Application.DTOs.Output;
using BackBase.Domain.Enums;
using MediatR;

namespace BackBase.Application.Queries.GetGeneratedEnemy;

public sealed record GetGeneratedEnemyQuery(Guid UserId, QuestRank Rank, int? Level)
    : IRequest<GeneratedEnemyOutput>;
