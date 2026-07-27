using BackBase.Domain.Enums;
using BackBase.Domain.ValueObjects;

namespace BackBase.Application.DTOs.Output;

public sealed record RankBracketReportOutput(
    QuestRank Rank,
    IReadOnlyList<LevelBracketReportOutput> Brackets)
{
    public static RankBracketReportOutput FromDomain(RankBracketReport report) =>
        new(
            report.Rank,
            report.Brackets.Select(LevelBracketReportOutput.FromDomain).ToList());
}
