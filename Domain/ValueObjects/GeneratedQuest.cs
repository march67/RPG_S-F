using BackBase.Domain.Enums;

namespace BackBase.Domain.ValueObjects;

public sealed record GeneratedQuest(
    QuestRank Rank,
    int Cost,
    long Xp,
    long Gold,
    double XpShare,
    double AppliedRewardFactor,
    GeneratedEnemy Enemy,
    string Title,
    string Description);
