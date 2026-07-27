namespace BackBase.API.DTOs;

public sealed record LevelBracketReportResponseDto(
    int Level,
    IReadOnlyList<MatchupReportResponseDto> Matchups);
