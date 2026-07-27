namespace BackBase.API.DTOs;

public sealed record AdminPlayerResponseDto(Guid UserId, string? Name, int? Level, string RoleName);
