using BackBase.Domain.Entities;
using BackBase.Domain.Enums;

namespace BackBase.Application.DTOs.Output;

public sealed record GuildMemberOutput(Guid MembershipId, Guid UserId, GuildRole Role, DateTime JoinedAt)
{
    public static GuildMemberOutput FromEntity(GuildMembership membership)
    {
        return new GuildMemberOutput(membership.Id, membership.UserId, membership.Role, membership.JoinedAt);
    }
}
