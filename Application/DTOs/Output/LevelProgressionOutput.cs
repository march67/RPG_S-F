using BackBase.Domain.Entities;

namespace BackBase.Application.DTOs.Output;

public sealed record LevelProgressionOutput(
    long XpIntoCurrentLevel,
    long XpForNextLevel,
    bool IsMaxLevel)
{
    public static LevelProgressionOutput FromEntity(Character character) =>
        new(character.XpIntoCurrentLevel, character.XpForNextLevel, character.IsMaxLevel);
}
