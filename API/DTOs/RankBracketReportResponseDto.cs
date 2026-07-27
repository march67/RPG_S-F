using BackBase.Domain.Enums;

namespace BackBase.API.DTOs;

public sealed record RankBracketReportResponseDto(
    QuestRank Rank,
    IReadOnlyList<LevelBracketReportResponseDto> Brackets);
