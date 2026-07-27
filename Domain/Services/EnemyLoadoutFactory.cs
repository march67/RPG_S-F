using BackBase.Domain.Common;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Interfaces;
using BackBase.Domain.ValueObjects;

namespace BackBase.Domain.Services;

public static class EnemyLoadoutFactory
{
    private const double BasisPointsPerPercent = 100.0;
    private const double BasisPointsToFraction = 10_000.0;
    private const double ArmorPctFullCap = GameMath.PercentScale;

    public static CombatantSnapshot Build(
        int level,
        QuestRank rank,
        CharacterClass characterClass,
        IRandomSource rng,
        string? name = null)
    {
        ArgumentNullException.ThrowIfNull(rng);
        DomainGuards.EnsureValidLevel(level);

        if (!EnemyRankScaling.ByRank.TryGetValue(rank, out var scaling))
            throw new DomainException(EnemyDomainErrors.UnknownRank);

        var perfect = RepresentativeLoadoutFactory.PerfectInputsFor(characterClass, level);
        var profile = CharacterClassDefinitions.Profiles[characterClass];
        var scaled = ScaleInputs(perfect, scaling, profile, rng);
        var enemyName = name ?? EnemyNamesByRank.NamesByRank[rank];

        return RepresentativeLoadoutFactory.BuildSnapshotFromInputs(scaled, CombatantKind.Enemy, enemyName);
    }

    public static GeneratedEnemy BuildGenerated(
        int level,
        QuestRank rank,
        CharacterClass characterClass,
        IRandomSource rng)
    {
        ArgumentNullException.ThrowIfNull(rng);
        DomainGuards.EnsureValidLevel(level);

        if (!EnemyRankScaling.ByRank.TryGetValue(rank, out var scaling))
            throw new DomainException(EnemyDomainErrors.UnknownRank);

        var perfect = RepresentativeLoadoutFactory.PerfectInputsFor(characterClass, level);
        var profile = CharacterClassDefinitions.Profiles[characterClass];
        var scaled = ScaleInputs(perfect, scaling, profile, rng);

        return new GeneratedEnemy(
            Name: EnemyNamesByRank.NamesByRank[rank],
            Class: characterClass,
            Level: level,
            StrengthLevel: scaled.StrengthLevel,
            AgilityLevel: scaled.AgilityLevel,
            IntelligenceLevel: scaled.IntelligenceLevel,
            CritChanceLevel: CombatBalanceConstants.CritChanceLevel,
            Armor: scaled.ArmorInput);
    }

    private static ClassLoadoutInputs ScaleInputs(
        ClassLoadoutInputs perfect, RankScaling scaling, CharacterClassProfile profile, IRandomSource rng)
    {
        var fraction = rng.NextDouble(scaling.FractionMin, scaling.FractionMax);
        var jitter = scaling.JitterPercent;

        var strengthLevel = ApplyJitter(perfect.StrengthLevel * fraction, jitter, rng);
        var agilityLevel = ApplyJitter(perfect.AgilityLevel * fraction, jitter, rng);
        var intelligenceLevel = ApplyJitter(perfect.IntelligenceLevel * fraction, jitter, rng);
        var itemPrimary = ApplyJitter(perfect.ItemPrimary * fraction, jitter, rng);
        var itemVitality = ApplyJitter(perfect.ItemVitality * fraction, jitter, rng);
        var itemCritPoints = ApplyJitter(perfect.ItemCritPoints * fraction, jitter, rng);
        var itemCritDamage = ApplyJitter(perfect.ItemCritDamage * fraction, jitter, rng);
        var weaponMin = ApplyJitter(perfect.WeaponMin * fraction, jitter, rng);
        var weaponMax = ApplyJitter(perfect.WeaponMax * fraction, jitter, rng);

        // Independent jitter draws on min/max can invert the range when min jitters up and max jitters down.
        // Clamp max to min to preserve the DamageRange invariant (max >= min) downstream.
        if (weaponMax < weaponMin)
            weaponMax = weaponMin;

        // Armor draws are a PERCENTAGE OF THE CLASS CAP; draws above 100% saturate at the cap.
        var armorPctDraw = rng.NextInt(scaling.ArmorPctMin, scaling.ArmorPctMax);
        var armorPctClamped = Math.Min(armorPctDraw, (int)ArmorPctFullCap);
        var enemyArmorPercent = (int)Math.Round(armorPctClamped * profile.ArmorPercent / ArmorPctFullCap);

        return new ClassLoadoutInputs(
            Class: perfect.Class,
            Level: perfect.Level,
            StrengthLevel: strengthLevel,
            AgilityLevel: agilityLevel,
            IntelligenceLevel: intelligenceLevel,
            ItemPrimary: itemPrimary,
            ItemVitality: itemVitality,
            ItemCritPoints: itemCritPoints,
            ItemCritDamage: itemCritDamage,
            ArmorInput: enemyArmorPercent,
            WeaponMin: weaponMin,
            WeaponMax: weaponMax);
    }

    private static int ApplyJitter(double value, double jitterPercent, IRandomSource rng)
    {
        var maxBps = (int)(jitterPercent * BasisPointsPerPercent);
        var bps = rng.NextInt(-maxBps, maxBps);
        var jittered = value * (1.0 + bps / BasisPointsToFraction);
        return Math.Max(1, (int)Math.Round(jittered));
    }
}
