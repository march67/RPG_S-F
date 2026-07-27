using BackBase.Domain.ValueObjects;

namespace BackBase.Application.DTOs.Output;

public sealed record LevelBracketReportOutput(
    int Level,
    IReadOnlyList<MatchupReportOutput> Matchups)
{
    public static LevelBracketReportOutput FromDomain(LevelBracketReport report) =>
        new(
            report.Level,
            report.Matchups.Select(MatchupReportOutput.FromDomain).ToList());
}
