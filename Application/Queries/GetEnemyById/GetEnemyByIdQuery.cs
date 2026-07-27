namespace BackBase.Application.Queries.GetEnemyById;

using BackBase.Application.DTOs.Output;
using MediatR;

public sealed record GetEnemyByIdQuery(Guid Id) : IRequest<EnemyOutput>;
