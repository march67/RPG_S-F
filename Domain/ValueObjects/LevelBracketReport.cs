namespace BackBase.Domain.ValueObjects;

public sealed record LevelBracketReport(
    int Level,
    IReadOnlyList<MatchupReport> Matchups);
