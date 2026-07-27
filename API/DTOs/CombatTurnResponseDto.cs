using BackBase.Application.DTOs.Output;
using BackBase.Domain.Enums;

namespace BackBase.API.DTOs;

public sealed record CombatTurnResponseDto(
    int TurnNumber,
    Guid AttackerId,
    Guid DefenderId,
    CombatAction Action,
    int Damage,
    int DefenderHpAfter,
    bool IsCritical)
{
    public static CombatTurnResponseDto FromOutput(CombatTurnOutput output) =>
        new(output.TurnNumber, output.AttackerId, output.DefenderId,
            output.Action, output.Damage, output.DefenderHpAfter, output.IsCritical);
}
