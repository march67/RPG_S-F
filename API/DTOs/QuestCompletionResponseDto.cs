using BackBase.API.Mappings;
using BackBase.Application.DTOs.Output;

namespace BackBase.API.DTOs;

public sealed record QuestCompletionResponseDto(
    bool IsVictory,
    CombatResponseDto Combat,
    long XpGained,
    long GoldGained,
    int RemainingEnergy,
    QuestCharacterProgressResponseDto Progression,
    ItemResponseDto? DroppedItem,
    bool IsInventoryFull)
{
    public static QuestCompletionResponseDto FromOutput(CompleteQuestResult output) => new(
        output.IsVictory,
        CombatResponseDto.FromOutput(output.Combat),
        output.XpGained,
        output.GoldGained,
        output.RemainingEnergy,
        QuestCharacterProgressResponseDto.FromOutput(output.Progression),
        output.DroppedItem?.ToItemResponseDto(),
        output.IsInventoryFull);
}
