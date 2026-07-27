using BackBase.Domain.Enums;
using BackBase.Domain.ValueObjects;

namespace BackBase.Application.DTOs.Output;

public sealed record GeneratedQuestOutput(
    QuestRank Rank,
    int Cost,
    long Xp,
    long Gold,
    double XpShare,
    double AppliedRewardFactor,
    GeneratedEnemyOutput Enemy,
    string Title,
    string Description)
{
    public static GeneratedQuestOutput FromGenerated(GeneratedQuest quest) =>
        new(
            quest.Rank,
            quest.Cost,
            quest.Xp,
            quest.Gold,
            quest.XpShare,
            quest.AppliedRewardFactor,
            GeneratedEnemyOutput.FromGenerated(quest.Enemy),
            quest.Title,
            quest.Description);
}
