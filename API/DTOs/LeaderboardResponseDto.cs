using BackBase.Application.DTOs.Output;

namespace BackBase.API.DTOs;

public sealed record LeaderboardEntryResponseDto(
    int Rank,
    Guid CharacterId,
    string Name,
    int Level,
    int Elo,
    bool IsCaller,
    Guid? GuildId,
    string? GuildName);

public sealed record LeaderboardResponseDto(
    int CallerRank,
    int Window,
    IReadOnlyList<LeaderboardEntryResponseDto> Entries)
{
    public static LeaderboardResponseDto FromOutput(LeaderboardOutput output) =>
        new(
            output.CallerRank,
            output.Window,
            output.Entries
                .Select(e => new LeaderboardEntryResponseDto(e.Rank, e.CharacterId, e.Name, e.Level, e.Elo, e.IsCaller, e.GuildId, e.GuildName))
                .ToList());
}
