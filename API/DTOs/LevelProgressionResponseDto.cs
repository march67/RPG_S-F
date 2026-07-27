using BackBase.Application.DTOs.Output;

namespace BackBase.API.DTOs;

public sealed record LevelProgressionResponseDto(
    long XpIntoCurrentLevel,
    long XpForNextLevel,
    bool IsMaxLevel)
{
    public static LevelProgressionResponseDto FromOutput(LevelProgressionOutput output) =>
        new(
            output.XpIntoCurrentLevel,
            output.XpForNextLevel,
            output.IsMaxLevel);
}
