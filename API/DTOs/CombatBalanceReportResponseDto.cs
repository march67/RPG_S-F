namespace BackBase.API.DTOs;

public sealed record CombatBalanceReportResponseDto(
    IReadOnlyList<RankBracketReportResponseDto> RankBrackets);
