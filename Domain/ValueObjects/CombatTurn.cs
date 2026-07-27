using BackBase.Domain.Enums;

namespace BackBase.Domain.ValueObjects;

public sealed record CombatTurn(
    int TurnNumber,
    Guid AttackerId,
    Guid DefenderId,
    CombatAction Action,
    int Damage,
    int DefenderHpAfter,
    bool IsCritical);
