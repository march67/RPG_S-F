using BackBase.Application.DTOs.Output;

namespace BackBase.API.DTOs;

public sealed record MyQuestsResponseDto(
    CharacterEnergyResponseDto Energy,
    IReadOnlyList<QuestResponseDto> Quests)
{
    public static MyQuestsResponseDto FromOutput(MyQuestsOutput output) =>
        new(
            CharacterEnergyResponseDto.FromOutput(output.Energy),
            output.Quests.Select(QuestResponseDto.FromOutput).ToList());
}
