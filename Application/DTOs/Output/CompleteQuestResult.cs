namespace BackBase.Application.DTOs.Output;

public sealed record CompleteQuestResult(
    bool IsVictory,
    CombatOutput Combat,
    long XpGained,
    long GoldGained,
    int RemainingEnergy,
    QuestCharacterProgressOutput Progression,
    ItemOutput? DroppedItem,
    bool IsInventoryFull);
