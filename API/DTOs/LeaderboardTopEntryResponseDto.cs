namespace BackBase.API.DTOs;

public sealed record LeaderboardTopEntryResponseDto(
    int Rank,
    Guid CharacterId,
    string Name,
    int Level,
    int Elo);
