namespace BackBase.API.Mappings;

using BackBase.API.DTOs;
using BackBase.Application.DTOs.Output;

public static class CombatBalanceMapper
{
    public static CombatBalanceReportResponseDto ToCombatBalanceReportResponseDto(
        this CombatBalanceReportOutput output) =>
        new(output.RankBrackets.Select(ToRankBracketReportResponseDto).ToList());

    private static RankBracketReportResponseDto ToRankBracketReportResponseDto(
        RankBracketReportOutput output) =>
        new(output.Rank, output.Brackets.Select(ToLevelBracketReportResponseDto).ToList());

    private static LevelBracketReportResponseDto ToLevelBracketReportResponseDto(
        LevelBracketReportOutput output) =>
        new(output.Level, output.Matchups.Select(ToMatchupReportResponseDto).ToList());

    private static MatchupReportResponseDto ToMatchupReportResponseDto(MatchupReportOutput output) =>
        new(
            output.Matchup,
            output.SideA,
            output.SideB,
            output.Winner,
            output.WinRateA,
            output.WinRateB,
            output.AvgWinnerHpRemaining,
            output.AvgWinnerHpRemainingPct,
            output.AvgRounds,
            output.AvgTurns);
}
