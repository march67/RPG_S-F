namespace BackBase.Domain.Constants;

public static class GuildDomainErrors
{
    public const string FounderUserIdRequired = "Founder UserId cannot be empty.";
    public const string NameRequired = "Guild name is required.";
    public static readonly string NameLengthInvalid =
        $"Guild name must be between {GuildConstants.NameMinLength} and {GuildConstants.NameMaxLength} characters.";
    public static readonly string DescriptionTooLong =
        $"Guild description must not exceed {GuildConstants.DescriptionMaxLength} characters.";
    public const string GuildIdRequired = "GuildId cannot be empty.";
    public const string MemberUserIdRequired = "Member UserId cannot be empty.";
    public const string CallerUserIdRequired = "Caller UserId cannot be empty.";
    public const string CallerNotChief = "Only the guild chief can perform this action.";
    public static readonly string GuildFull = $"Guild cannot exceed {GuildConstants.MaxMembers} members.";
    public const string MemberAlreadyInGuild = "User is already a member of this guild.";
    public const string MemberNotInGuild = "User is not a member of this guild.";
    public const string CannotKickChief = "The guild chief cannot be removed.";
    public const string ChiefCannotLeave = "The guild chief cannot leave the guild. Transfer chieftainship first.";
    public const string NotAMember = "You are not a member of this guild.";
    public const string AlreadyChief = "The target user is already the guild chief.";
}
