namespace BackBase.Application.Commands.StartPveCombat;

using BackBase.Application.DTOs.Output;
using MediatR;

public sealed record StartPveCombatCommand(Guid UserId, Guid EnemyId) : IRequest<CombatOutput>;
