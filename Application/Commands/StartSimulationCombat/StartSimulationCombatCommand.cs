namespace BackBase.Application.Commands.StartSimulationCombat;

using BackBase.Application.DTOs.Output;
using MediatR;

public sealed record StartSimulationCombatCommand(Guid AttackerEnemyId, Guid DefenderEnemyId) : IRequest<CombatOutput>;
