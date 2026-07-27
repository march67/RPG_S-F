namespace BackBase.API.DTOs;

using BackBase.Application.DTOs.Output;

public record UserProfileResponseDto(Guid UserId, string? AvatarUrl, bool IsDeactivated)
{
    public static UserProfileResponseDto FromOutput(UserAccountInfo output)
    {
        return new UserProfileResponseDto(output.UserId, output.AvatarUrl, output.IsDeactivated);
    }
}
