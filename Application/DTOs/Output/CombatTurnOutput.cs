using BackBase.Domain.Enums;
using BackBase.Domain.ValueObjects;

namespace BackBase.Application.DTOs.Output;

public sealed record CombatTurnOutput(
    int TurnNumber,
    Guid AttackerId,
    Guid DefenderId,
    CombatAction Action,
    int Damage,
    int DefenderHpAfter,
    bool IsCritical)
{
    public static CombatTurnOutput FromTurn(CombatTurn turn)
    {
        ArgumentNullException.ThrowIfNull(turn);
        return new CombatTurnOutput(
            turn.TurnNumber,
            turn.AttackerId,
            turn.DefenderId,
            turn.Action,
            turn.Damage,
            turn.DefenderHpAfter,
            turn.IsCritical);
    }
}
