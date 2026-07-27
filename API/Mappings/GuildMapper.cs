namespace BackBase.API.Mappings;

using BackBase.API.DTOs;
using BackBase.Application.DTOs.Output;

public static class GuildMapper
{
    public static GuildResponseDto ToGuildResponseDto(this GuildOutput output) =>
        new(
            output.Id,
            output.Name,
            output.Description,
            output.CreatedAt,
            output.Members.Select(m => m.ToGuildMemberResponseDto()).ToList());

    public static GuildMemberResponseDto ToGuildMemberResponseDto(this GuildMemberOutput output) =>
        new(output.MembershipId, output.UserId, output.Role, output.JoinedAt);
}
