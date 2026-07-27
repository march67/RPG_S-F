namespace BackBase.Application.Constants;

using BackBase.Domain.Constants;

public static class GuildErrorMessages
{
    public const string NameAlreadyTaken = "A guild with this name already exists";
    public const string UserAlreadyInGuild = "You already belong to a guild";
    public const string GuildNotFound = "Guild not found";
    public const string NameRequired = "Guild name is required";
    public static readonly string NameLengthInvalid =
        $"Guild name must be between {GuildConstants.NameMinLength} and {GuildConstants.NameMaxLength} characters";
    public static readonly string DescriptionTooLong =
        $"Guild description must not exceed {GuildConstants.DescriptionMaxLength} characters";
    public const string UserIdRequired = "User ID is required";
    public const string GuildIdRequired = "Guild ID is required";
    public const string TargetUserNotFound = "Target user not found";
    public const string TargetUserAlreadyInGuild = "Target user already belongs to a guild";
    public const string TargetUserIdRequired = "Target user ID is required";
    public const string PseudoRequired = "Character name is required";
    public static readonly string PseudoLengthInvalid =
        $"Character name must be between {CharacterConstants.MinNameLength} and {CharacterConstants.MaxNameLength} characters";
    public const string MemberNotInGuild = "Member not found in this guild";
    public const string NotAMember = "You are not a member of this guild";
    public const string NewChiefUserIdRequired = "New chief user ID is required";
    public const string NewChiefNotInGuild = "Target user is not a member of this guild";
}
