using BackBase.Domain.ValueObjects;

namespace BackBase.Application.DTOs.Output;

public readonly record struct LeaderboardEntryOutput(
    int Rank,
    Guid CharacterId,
    string Name,
    int Level,
    int Elo,
    bool IsCaller,
    Guid? GuildId,
    string? GuildName);

public sealed record LeaderboardOutput(
    int CallerRank,
    int Window,
    IReadOnlyList<LeaderboardEntryOutput> Entries)
{
    public static LeaderboardOutput FromWindow(LeaderboardWindow window) =>
        new(
            window.CallerRank,
            window.Window,
            window.Entries
                .Select(e => new LeaderboardEntryOutput(e.Rank, e.CharacterId, e.Name, e.Level, e.Elo, e.IsCaller, e.GuildId, e.GuildName))
                .ToList());
}
