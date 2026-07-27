namespace BackBase.API.DTOs;

public sealed record GuildResponseDto(
    Guid Id,
    string Name,
    string? Description,
    DateTime CreatedAt,
    IReadOnlyList<GuildMemberResponseDto> Members);
