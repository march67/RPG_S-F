using BackBase.Domain.Entities;
using BackBase.Domain.Enums;

namespace BackBase.Application.DTOs.Output;

public sealed record QuestOutput(
    Guid Id,
    QuestRank Rank,
    int Cost,
    long Xp,
    long Gold,
    GeneratedEnemyOutput Enemy,
    string Title,
    string Description,
    QuestSlotState State,
    DateTime? AvailableAt)
{
    public static QuestOutput FromEntity(Quest quest, DateTime utcNow) =>
        new(
            quest.Id,
            quest.Rank,
            quest.Cost,
            quest.Xp,
            quest.Gold,
            GeneratedEnemyOutput.FromGenerated(quest.Enemy),
            quest.Title,
            quest.Description,
            quest.IsAvailableAt(utcNow) ? QuestSlotState.Available : QuestSlotState.Pending,
            quest.AvailableAt);
}
