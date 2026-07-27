using BackBase.Domain.Enums;

namespace BackBase.Domain.ValueObjects;

public sealed record RankBracketReport(
    QuestRank Rank,
    IReadOnlyList<LevelBracketReport> Brackets);
