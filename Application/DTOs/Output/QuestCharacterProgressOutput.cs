namespace BackBase.Application.DTOs.Output;

public sealed record QuestCharacterProgressOutput(
    int PreviousLevel,
    int NewLevel,
    long NewTotalXp,
    long NewGold,
    LevelProgressionOutput LevelProgression);
