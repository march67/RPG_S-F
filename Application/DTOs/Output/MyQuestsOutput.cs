namespace BackBase.Application.DTOs.Output;

public sealed record MyQuestsOutput(
    CharacterEnergyOutput Energy,
    IReadOnlyList<QuestOutput> Quests);
