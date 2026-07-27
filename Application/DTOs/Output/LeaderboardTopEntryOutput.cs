namespace BackBase.Application.DTOs.Output;

public readonly record struct LeaderboardTopEntryOutput(
    int Rank,
    Guid CharacterId,
    string Name,
    int Level,
    int Elo);
