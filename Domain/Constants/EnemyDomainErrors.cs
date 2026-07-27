namespace BackBase.Domain.Constants;

public static class EnemyDomainErrors
{
    public const string NameRequired = "Name is required.";
    public static readonly string NameLengthInvalid =
        $"Name must be between {EnemyConstants.MinNameLength} and {EnemyConstants.MaxNameLength} characters.";
    public static readonly string DescriptionTooLong =
        $"Description must be at most {EnemyConstants.MaxDescriptionLength} characters.";
    public const string UnknownClass = "Unknown character class.";
    public static readonly string LevelOutOfRange =
        $"Level must be between 1 and {CharacterConstants.MaxLevel}.";
    public const string StrengthLevelInvalid = "StrengthLevel must be >= 1.";
    public const string AgilityLevelInvalid = "AgilityLevel must be >= 1.";
    public const string IntelligenceLevelInvalid = "IntelligenceLevel must be >= 1.";
    public const string CritChanceLevelInvalid = "CritChanceLevel must be >= 1.";
    public const string UnknownRank = "Unknown quest rank.";
    public static readonly string ArmorOutOfRange =
        $"Armor must be between 0 and {EnemyConstants.MaxEnemyArmor}.";
    public const string RankScalingFractionNotFinite = "RankScaling fraction values must be finite.";
    public const string RankScalingFractionOrder = "RankScaling FractionMax must be >= FractionMin.";
    public const string RankScalingArmorNegative = "RankScaling ArmorPctMin must be >= 0.";
    public const string RankScalingArmorOrder = "RankScaling ArmorPctMax must be >= ArmorPctMin.";
    public const string RankScalingJitterInvalid = "RankScaling JitterPercent must be a finite non-negative value.";
}
