using BackBase.Application.DTOs.Output;
using BackBase.Domain.Enums;

namespace BackBase.API.DTOs;

public sealed record QuestResponseDto(
    Guid Id,
    QuestRank Rank,
    int Cost,
    long Xp,
    long Gold,
    GeneratedEnemyResponseDto Enemy,
    string Title,
    string Description,
    QuestSlotState State,
    DateTime? AvailableAt)
{
    public static QuestResponseDto FromOutput(QuestOutput output) =>
        new(
            output.Id,
            output.Rank,
            output.Cost,
            output.Xp,
            output.Gold,
            GeneratedEnemyResponseDto.FromOutput(output.Enemy),
            output.Title,
            output.Description,
            output.State,
            output.AvailableAt);
}
