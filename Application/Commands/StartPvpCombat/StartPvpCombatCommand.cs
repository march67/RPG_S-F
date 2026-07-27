namespace BackBase.Application.Commands.StartPvpCombat;

using BackBase.Application.DTOs.Output;
using MediatR;

public sealed record StartPvpCombatCommand(Guid UserId, Guid OpponentCharacterId) : IRequest<CombatOutput>;
