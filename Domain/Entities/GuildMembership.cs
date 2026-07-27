using BackBase.Domain.Common;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;

namespace BackBase.Domain.Entities;

public sealed class GuildMembership : Entity
{
    public Guid GuildId { get; private set; }
    public Guid UserId { get; private set; }
    public GuildRole Role { get; private set; }
    public DateTime JoinedAt { get; private set; }

    private GuildMembership() { }

    internal static GuildMembership Create(Guid guildId, Guid userId, GuildRole role, DateTime utcNow)
    {
        if (guildId == Guid.Empty)
            throw new DomainException(GuildDomainErrors.GuildIdRequired);
        if (userId == Guid.Empty)
            throw new DomainException(GuildDomainErrors.MemberUserIdRequired);

        return new GuildMembership
        {
            Id = Guid.NewGuid(),
            GuildId = guildId,
            UserId = userId,
            Role = role,
            JoinedAt = utcNow
        };
    }

    internal void PromoteToChief()
    {
        Role = GuildRole.Chief;
    }

    internal void DemoteToMember()
    {
        Role = GuildRole.Member;
    }
}
