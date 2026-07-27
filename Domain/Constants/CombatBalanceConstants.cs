namespace BackBase.Domain.Constants;

public static class CombatBalanceConstants
{
    public const int MinTestableLevel = 1;
    public const int MaxTestableLevel = 500;

    public const int MaxLevelsPerRequest = 20;

    public const int MinSamples = 1;
    public const int MaxSamples = 200;
    public const int DefaultSamples = 50;

    public const int DefaultSeed = 123;

    /// <remarks>
    /// 7 primary / 5 secondary attribute points per character level — official tuning per AB#801.
    /// Used by <see cref="Services.RepresentativeLoadoutFactory"/> BoughtLevels and by
    /// <see cref="Services.EnemyLoadoutFactory"/> via <see cref="ValueObjects.ClassLoadoutInputs"/>.
    /// </remarks>
    public const int PrimaryAttributePointsPerLevel = 7;
    public const int SecondaryAttributePointsPerLevel = 5;

    public const int CritChanceLevel = 8;

    public const double LegendaryMultiplier = 2.5;
    // 1 weapon slot + 7 non-weapon slots (ItemSlot enum has a gap at value 2).
    public const int ItemSlots = 8;

    public const double PrimaryPerSlotPerLevel = 0.4;
    public const double VitalityPerSlotPerLevel = 0.4;
    public const double CritChancePerSlotPerLevel = 2.5;
    public const double CritDamagePerSlotPerLevel = 2.0;

    /// <summary>
    /// Seed stride between rank brackets in <see cref="Services.CombatBalanceSimulator"/>.
    /// Keeps per-rank RNG sequences independent: each rank consumes at most
    /// <see cref="MaxLevelsPerRequest"/> levels * 9 matchups per level * <see cref="MaxSamples"/>
    /// fights, so striding by that product ensures non-overlapping streams across ranks.
    /// </summary>
    public const int MatchupsPerLevel = 9;
    public const int RankStride = MaxLevelsPerRequest * MatchupsPerLevel * MaxSamples;
}
