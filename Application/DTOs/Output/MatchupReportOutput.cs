using BackBase.Domain.ValueObjects;

namespace BackBase.Application.DTOs.Output;

public sealed record MatchupReportOutput(
    string Matchup,
    string SideA,
    string SideB,
    string Winner,
    double WinRateA,
    double WinRateB,
    double AvgWinnerHpRemaining,
    double AvgWinnerHpRemainingPct,
    double AvgRounds,
    double AvgTurns)
{
    public static MatchupReportOutput FromDomain(MatchupReport report) =>
        new(
            report.Matchup,
            report.SideA,
            report.SideB,
            report.Winner,
            report.WinRateA,
            report.WinRateB,
            report.AvgWinnerHpRemaining,
            report.AvgWinnerHpRemainingPct,
            report.AvgRounds,
            report.AvgTurns);
}
