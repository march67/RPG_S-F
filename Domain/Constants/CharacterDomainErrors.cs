namespace BackBase.Domain.Constants;

public static class CharacterDomainErrors
{
    public const string InsufficientGold = "Insufficient gold.";
    public const string InsufficientEnergy = "Insufficient energy.";
    public const string EnergyAmountMustBePositive = "Energy amount must be positive.";
    public const string UserIdRequired = "UserId cannot be empty.";
    public const string NameRequired = "Name is required.";
    public static readonly string NameLengthInvalid =
        $"Name must be between {CharacterConstants.MinNameLength} and {CharacterConstants.MaxNameLength} characters.";
    public const string LevelMustBePositive = "Level must be >= 1.";
    public const string ExperienceMustBePositive = "Experience amount must be positive.";
    public const string UnknownUpgradeableStat = "Unknown upgradeable stat.";
    public const string GoldAmountMustBePositive = "Gold amount must be positive.";
    public const string AttributeLevelMustBePositive = "Attribute level must be >= 1.";
    public const string GoldMustBeNonNegative = "Gold must be >= 0.";
    public static readonly string LevelOutOfRange =
        $"Level must be between 1 and {CharacterConstants.MaxLevel}.";
}
