namespace BackBase.API.DTOs;

public sealed record MatchupReportResponseDto(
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
