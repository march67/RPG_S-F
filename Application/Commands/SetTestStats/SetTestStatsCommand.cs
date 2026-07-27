using BackBase.Application.DTOs.Output;
using MediatR;

namespace BackBase.Application.Commands.SetTestStats;

public sealed record SetTestStatsCommand(
    Guid UserId,
    int Strength,
    int Agility,
    int Intelligence,
    int CritChance) : IRequest<CharacterOutput>;
