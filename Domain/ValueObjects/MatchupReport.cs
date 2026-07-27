namespace BackBase.Domain.ValueObjects;

public sealed record MatchupReport(
    string Matchup,
    string SideA,
    string SideB,
    string Winner,
    double WinRateA,
    double WinRateB,
    double AvgWinnerHpRemaining,
    double AvgWinnerHpRemainingPct,
    double AvgRounds,
    double AvgTurns);
