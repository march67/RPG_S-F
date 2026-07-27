namespace BackBase.Application.DTOs.Output;

public record UserAccountInfo(Guid UserId, string Email, string? AvatarUrl, bool IsDeactivated);
