using BackBase.Domain.Enums;

namespace BackBase.Domain.ValueObjects;

public sealed record CombatResult(
    CombatOutcome Outcome,
    Guid? WinnerId,
    CombatantKind? WinnerKind,
    CombatantSnapshot Attacker,
    CombatantSnapshot Defender,
    IReadOnlyList<CombatTurn> Turns);
