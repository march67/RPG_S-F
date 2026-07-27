using BackBase.Domain.Enums;

namespace BackBase.Application.DTOs.Output;

public sealed record CombatLogListItemOutput(
    Guid Id,
    CombatType CombatType,
    string OpponentName,
    CombatLogOutcome Outcome,
    bool IsAttacker,
    int TotalTurns,
    int ExperienceGained,
    int GoldGained,
    DateTime CreatedAt);
