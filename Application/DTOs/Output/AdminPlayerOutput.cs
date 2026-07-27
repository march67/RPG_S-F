namespace BackBase.Application.DTOs.Output;

public sealed record AdminPlayerOutput(Guid UserId, string? Name, int? Level, string RoleName);
