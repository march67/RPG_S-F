using BackBase.Application.DTOs.Output;

namespace BackBase.API.DTOs;

public sealed record QuestCharacterProgressResponseDto(
    int PreviousLevel,
    int NewLevel,
    long NewTotalXp,
    long NewGold,
    LevelProgressionResponseDto LevelProgression)
{
    public static QuestCharacterProgressResponseDto FromOutput(QuestCharacterProgressOutput output) => new(
        output.PreviousLevel,
        output.NewLevel,
        output.NewTotalXp,
        output.NewGold,
        LevelProgressionResponseDto.FromOutput(output.LevelProgression));
}
