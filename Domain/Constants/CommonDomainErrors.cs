namespace BackBase.Domain.Constants;

public static class CommonDomainErrors
{
    public static readonly string LevelOutOfRange =
        $"Level must be between 1 and {CharacterConstants.MaxLevel}.";
    public const string UnknownPrimaryAttribute = "Unknown primary attribute.";
    public const string UnknownCharacterClass = "Unknown character class.";
    public static string NonNegative(string name) => $"{name} cannot be negative.";
}
