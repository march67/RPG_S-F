using BackBase.Domain.ValueObjects;

namespace BackBase.Application.DTOs.Output;

public sealed record CombatBalanceReportOutput(
    IReadOnlyList<RankBracketReportOutput> RankBrackets)
{
    public static CombatBalanceReportOutput FromDomain(CombatBalanceReport report) =>
        new(report.RankBrackets.Select(RankBracketReportOutput.FromDomain).ToList());
}
