namespace BackBase.Application.Queries.GetCombatLogById;

using BackBase.Application.DTOs.Output;
using MediatR;

public sealed record GetCombatLogByIdQuery(Guid CombatLogId, Guid RequestingUserId) : IRequest<CombatLogDetailOutput>;
