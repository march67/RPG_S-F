namespace BackBase.Application.Constants;

public static class CharacterErrorMessages
{
    public const string NameAlreadyTaken = "A character with this name already exists";
    public const string UserAlreadyHasCharacter = "You already have a character";
    public const string CharacterCreationConflict = "Character could not be created due to a conflict";
    public const string CharacterNotFound = "Character not found";
    public const string CharacterAccessForbidden = "You do not have access to this character";
    public const string UserIdRequired = "User ID is required";
    public const string IdRequired = "Character ID is required";
    public const string NameRequired = "Character name is required";
    public const string NameLengthInvalid = "Character name must be between 3 and 16 characters";
    public const string InvalidClass = "Invalid character class";
    public const string InsufficientGold = "Not enough gold to upgrade this attribute";
    public const string InvalidAttribute = "Invalid attribute";
    public const string CharacterUpdateConflict = "Character was modified concurrently. Please retry.";
    public const string GoldMustBeNonNegative = "Gold must be >= 0";
    public const string AttributeMustBePositive = "Attribute value must be >= 1";
}
