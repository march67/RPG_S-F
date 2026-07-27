using BackBase.Domain.Common;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.ValueObjects;

namespace BackBase.Domain.Services;

public static class CharacterStatsCalculator
{
    public static int CalculateHp(
        CharacterClass characterClass,
        int level,
        int mainStat,
        int itemVitality = DerivedStatsFormulas.NoItemBonus)
    {
        DomainGuards.EnsureValidLevel(level);
        DomainGuards.EnsureNonNegative(mainStat, nameof(mainStat));
        DomainGuards.EnsureNonNegative(itemVitality, nameof(itemVitality));
        if (!DerivedStatsFormulas.HpClassMultipliers.TryGetValue(characterClass, out var multiplier))
            throw new DomainException($"No HP multiplier defined for class '{characterClass}'.");

        var value =
            (DerivedStatsFormulas.HpBaseLevelOffset + level + itemVitality) * mainStat * multiplier
            / DerivedStatsFormulas.HpDivisor;
        return Math.Max(1, (int)Math.Floor(value));
    }

    public static DamageRange CalculateDamageRange(
        CharacterClass characterClass,
        int level,
        int strength,
        int agility,
        int intelligence,
        int weaponDamageMin,
        int weaponDamageMax)
    {
        DomainGuards.EnsureValidLevel(level);
        DomainGuards.EnsureNonNegative(strength, nameof(strength));
        DomainGuards.EnsureNonNegative(agility, nameof(agility));
        DomainGuards.EnsureNonNegative(intelligence, nameof(intelligence));
        DomainGuards.EnsureNonNegative(weaponDamageMin, nameof(weaponDamageMin));
        DomainGuards.EnsureNonNegative(weaponDamageMax, nameof(weaponDamageMax));
        if (weaponDamageMax < weaponDamageMin)
            throw new DomainException("Weapon max damage must be greater than or equal to weapon min damage.");

        var mainStat = ResolveMainStat(characterClass, strength, agility, intelligence);
        var multiplier = mainStat / DerivedStatsFormulas.DamagePrimaryStatDivisor;
        var min = (int)Math.Floor(multiplier * weaponDamageMin);
        var max = (int)Math.Floor(multiplier * weaponDamageMax);
        return new DamageRange(min, max);
    }

    public static int CalculateDefensePercent(CharacterClass characterClass, int level, int equipmentDefense)
    {
        DomainGuards.EnsureValidLevel(level);
        DomainGuards.EnsureNonNegative(equipmentDefense, nameof(equipmentDefense));
        if (!CharacterClassDefinitions.Profiles.TryGetValue(characterClass, out var profile))
            throw new DomainException($"No class profile defined for class '{characterClass}'.");

        return Math.Clamp(equipmentDefense / level, 0, profile.ArmorPercent);
    }

    public static int CalculateCritChancePercent(
        int level,
        int critPoints,
        int itemCritPoints = DerivedStatsFormulas.NoItemBonus)
    {
        DomainGuards.EnsureValidLevel(level);
        DomainGuards.EnsureNonNegative(critPoints, nameof(critPoints));
        DomainGuards.EnsureNonNegative(itemCritPoints, nameof(itemCritPoints));
        return Math.Clamp((critPoints + itemCritPoints) / level, 0, DerivedStatsFormulas.CritChanceCapPercent);
    }

    public static int CalculateCritDamagePercent(int level, int agility, int itemCritDamage)
    {
        DomainGuards.EnsureValidLevel(level);
        DomainGuards.EnsureNonNegative(agility, nameof(agility));
        DomainGuards.EnsureNonNegative(itemCritDamage, nameof(itemCritDamage));
        var value = DerivedStatsFormulas.CritDamageBaseFloorPercent
                    + (int)Math.Floor(
                        (DerivedStatsFormulas.CritDamageAgilityMultiplier * agility
                         + DerivedStatsFormulas.CritDamageItemMultiplier * itemCritDamage) / level);
        return Math.Clamp(
            value,
            DerivedStatsFormulas.CritDamageBaseFloorPercent,
            DerivedStatsFormulas.CritDamageCapPercent);
    }

    public static (int Min, int Max) ResolveEnemyWeaponDamage(int level)
    {
        DomainGuards.EnsureValidLevel(level);
        var levelGrowth = EnemyGenerationConstants.EnemyWeaponDamagePerLevel * (level - 1);
        var min = EnemyGenerationConstants.EnemyWeaponDamageBaseMin + (int)Math.Floor(levelGrowth);
        var max = EnemyGenerationConstants.EnemyWeaponDamageBaseMax + (int)Math.Floor(levelGrowth);
        return (min, max);
    }

    public static (int strength, int agility, int intelligence) ResolveAttributes(
        CharacterClass characterClass,
        int strengthLevel,
        int agilityLevel,
        int intelligenceLevel,
        int itemStrength = DerivedStatsFormulas.NoItemBonus,
        int itemAgility = DerivedStatsFormulas.NoItemBonus,
        int itemIntelligence = DerivedStatsFormulas.NoItemBonus)
    {
        DomainGuards.EnsureNonNegative(itemStrength, nameof(itemStrength));
        DomainGuards.EnsureNonNegative(itemAgility, nameof(itemAgility));
        DomainGuards.EnsureNonNegative(itemIntelligence, nameof(itemIntelligence));

        var profile = CharacterClassDefinitions.Profiles[characterClass];
        return (
            profile.BaseStrength + (strengthLevel - 1) + itemStrength,
            profile.BaseAgility + (agilityLevel - 1) + itemAgility,
            profile.BaseIntelligence + (intelligenceLevel - 1) + itemIntelligence);
    }

    public static int ResolveMainStat(CharacterClass characterClass, int strength, int agility, int intelligence)
    {
        if (!CharacterClassDefinitions.Profiles.TryGetValue(characterClass, out var profile))
            throw new DomainException($"No class profile defined for class '{characterClass}'.");

        return profile.PrimaryAttribute switch
        {
            PrimaryAttribute.Strength => strength,
            PrimaryAttribute.Agility => agility,
            PrimaryAttribute.Intelligence => intelligence,
            _ => throw new DomainException(CommonDomainErrors.UnknownPrimaryAttribute)
        };
    }
}
