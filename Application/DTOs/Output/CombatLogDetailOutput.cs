using BackBase.Domain.Enums;

namespace BackBase.Application.DTOs.Output;

public sealed record CombatLogDetailOutput(
    Guid Id,
    CombatType CombatType,
    string OpponentName,
    Guid? MonsterId,
    Guid? OpponentCharacterId,
    CombatLogOutcome Outcome,
    bool IsAttacker,
    int TotalTurns,
    IReadOnlyList<CombatTurnOutput> Turns,
    int ExperienceGained,
    int GoldGained,
    DateTime CreatedAt);
