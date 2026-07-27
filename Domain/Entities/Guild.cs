using BackBase.Domain.Common;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;

namespace BackBase.Domain.Entities;

public sealed class Guild : Entity
{
    public string Name { get; private set; }
    public string NormalizedName { get; private set; }
    public string? Description { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private readonly List<GuildMembership> _memberships = new();
    public IReadOnlyCollection<GuildMembership> Memberships => _memberships.AsReadOnly();

    private Guild()
    {
        Name = string.Empty;
        NormalizedName = string.Empty;
    }

    public static string NormalizeName(string name) => name.Trim().ToUpperInvariant();

    public static Guild Create(string name, string? description, Guid founderUserId, DateTime utcNow)
    {
        if (founderUserId == Guid.Empty)
            throw new DomainException(GuildDomainErrors.FounderUserIdRequired);
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException(GuildDomainErrors.NameRequired);

        var trimmedName = name.Trim();
        if (trimmedName.Length < GuildConstants.NameMinLength || trimmedName.Length > GuildConstants.NameMaxLength)
            throw new DomainException(GuildDomainErrors.NameLengthInvalid);

        string? normalizedDescription = null;
        if (description is not null)
        {
            var trimmedDescription = description.Trim();
            if (trimmedDescription.Length > GuildConstants.DescriptionMaxLength)
                throw new DomainException(GuildDomainErrors.DescriptionTooLong);
            normalizedDescription = string.IsNullOrWhiteSpace(trimmedDescription) ? null : trimmedDescription;
        }

        var guild = new Guild
        {
            Id = Guid.NewGuid(),
            Name = trimmedName,
            NormalizedName = NormalizeName(trimmedName),
            Description = normalizedDescription,
            CreatedAt = utcNow
        };

        guild._memberships.Add(GuildMembership.Create(guild.Id, founderUserId, GuildRole.Chief, utcNow));

        return guild;
    }

    public bool HasMember(Guid userId)
    {
        return _memberships.Any(m => m.UserId == userId);
    }

    public void EnsureIsChief(Guid callerUserId)
    {
        if (callerUserId == Guid.Empty)
            throw new DomainException(GuildDomainErrors.CallerUserIdRequired);

        var caller = _memberships.FirstOrDefault(m => m.UserId == callerUserId);
        if (caller is null || caller.Role != GuildRole.Chief)
            throw new ForbiddenDomainException(GuildDomainErrors.CallerNotChief);
    }

    public GuildMembership AddMember(Guid callerUserId, Guid targetUserId, DateTime utcNow)
    {
        EnsureIsChief(callerUserId);

        if (targetUserId == Guid.Empty)
            throw new DomainException(GuildDomainErrors.MemberUserIdRequired);

        if (_memberships.Count >= GuildConstants.MaxMembers)
            throw new GuildConflictDomainException(GuildDomainErrors.GuildFull);

        if (_memberships.Any(m => m.UserId == targetUserId))
            throw new GuildConflictDomainException(GuildDomainErrors.MemberAlreadyInGuild);

        var membership = GuildMembership.Create(Id, targetUserId, GuildRole.Member, utcNow);
        _memberships.Add(membership);
        return membership;
    }

    public void RemoveMember(Guid callerUserId, Guid targetUserId)
    {
        EnsureIsChief(callerUserId);

        if (targetUserId == Guid.Empty)
            throw new DomainException(GuildDomainErrors.MemberUserIdRequired);

        var membership = _memberships.FirstOrDefault(m => m.UserId == targetUserId);
        if (membership is null)
            throw new DomainException(GuildDomainErrors.MemberNotInGuild);

        if (membership.Role == GuildRole.Chief)
            throw new DomainException(GuildDomainErrors.CannotKickChief);

        _memberships.Remove(membership);
    }

    public GuildLeaveOutcome Leave(Guid callerUserId)
    {
        if (callerUserId == Guid.Empty)
            throw new DomainException(GuildDomainErrors.CallerUserIdRequired);

        var membership = _memberships.FirstOrDefault(m => m.UserId == callerUserId);
        if (membership is null)
            throw new DomainException(GuildDomainErrors.NotAMember);

        if (membership.Role == GuildRole.Chief)
        {
            if (_memberships.Count == 1)
            {
                _memberships.Remove(membership);
                return GuildLeaveOutcome.Disbanded;
            }

            throw new GuildConflictDomainException(GuildDomainErrors.ChiefCannotLeave);
        }

        _memberships.Remove(membership);
        return GuildLeaveOutcome.MemberRemoved;
    }

    public void TransferChief(Guid callerUserId, Guid newChiefUserId)
    {
        EnsureIsChief(callerUserId);

        if (newChiefUserId == Guid.Empty)
            throw new DomainException(GuildDomainErrors.MemberUserIdRequired);

        if (newChiefUserId == callerUserId)
            throw new GuildConflictDomainException(GuildDomainErrors.AlreadyChief);

        var newChief = _memberships.FirstOrDefault(m => m.UserId == newChiefUserId);
        if (newChief is null)
            throw new DomainException(GuildDomainErrors.MemberNotInGuild);

        var currentChief = _memberships.First(m => m.Role == GuildRole.Chief);
        currentChief.DemoteToMember();
        newChief.PromoteToChief();
    }
}
