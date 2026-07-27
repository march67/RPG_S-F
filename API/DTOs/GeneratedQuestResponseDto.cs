using BackBase.Application.DTOs.Output;
using BackBase.Domain.Enums;

namespace BackBase.API.DTOs;

public sealed record GeneratedQuestResponseDto(
    QuestRank Rank,
    int Cost,
    long Xp,
    long Gold,
    double XpShare,
    double AppliedRewardFactor,
    GeneratedEnemyResponseDto Enemy,
    string Title,
    string Description)
{
    public static GeneratedQuestResponseDto FromOutput(GeneratedQuestOutput output) =>
        new(
            output.Rank,
            output.Cost,
            output.Xp,
            output.Gold,
            output.XpShare,
            output.AppliedRewardFactor,
            GeneratedEnemyResponseDto.FromOutput(output.Enemy),
            output.Title,
            output.Description);
}
