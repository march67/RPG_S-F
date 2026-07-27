namespace BackBase.Application.Queries.GetAllEnemies;

using BackBase.Application.DTOs.Output;
using MediatR;

public sealed record GetAllEnemiesQuery : IRequest<IReadOnlyList<EnemyOutput>>;
