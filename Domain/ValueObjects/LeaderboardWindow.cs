namespace BackBase.Domain.ValueObjects;

public readonly record struct LeaderboardEntry(
    Guid CharacterId,
    string Name,
    int Level,
    int Elo,
    int Rank,
    bool IsCaller,
    Guid? GuildId,
    string? GuildName);

public sealed record LeaderboardWindow(
    int CallerRank,
    int Window,
    IReadOnlyList<LeaderboardEntry> Entries);
