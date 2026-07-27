using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.ValueObjects;

namespace BackBase.Domain.Services;

public static class RepresentativeLoadoutFactory
{
    public static ClassLoadoutInputs PerfectInputsFor(CharacterClass characterClass, int level)
    {
        var items = LegendaryItemBonuses(level);
        var (strengthLevel, agilityLevel, intelligenceLevel) = BoughtLevels(characterClass, level);
        var (weaponMin, weaponMax) = EffectiveWeaponRange(characterClass, level);
        var profile = CharacterClassDefinitions.Profiles[characterClass];
        // Sized so that CalculateDefensePercent (which divides by level) yields exactly the class cap.
        var armorInput = profile.ArmorPercent * level;

        return new ClassLoadoutInputs(
            Class: characterClass,
            Level: level,
            StrengthLevel: strengthLevel,
            AgilityLevel: agilityLevel,
            IntelligenceLevel: intelligenceLevel,
            ItemPrimary: items.Primary,
            ItemVitality: items.Vitality,
            ItemCritPoints: items.CritPoints,
            ItemCritDamage: items.CritDamage,
            ArmorInput: armorInput,
            WeaponMin: weaponMin,
            WeaponMax: weaponMax);
    }

    public static CombatantSnapshot BuildPlayer(CharacterClass characterClass, int level, string name)
    {
        var inputs = PerfectInputsFor(characterClass, level);
        return BuildSnapshotFromInputs(inputs, CombatantKind.Character, name);
    }

    internal static CombatantSnapshot BuildSnapshotFromInputs(
        ClassLoadoutInputs inputs, CombatantKind kind, string name)
    {
        var (strength, agility, intelligence) = CharacterStatsCalculator.ResolveAttributes(
            inputs.Class,
            inputs.StrengthLevel,
            inputs.AgilityLevel,
            inputs.IntelligenceLevel,
            itemStrength: ItemBonusForAttribute(inputs.Class, PrimaryAttribute.Strength, inputs.ItemPrimary),
            itemAgility: ItemBonusForAttribute(inputs.Class, PrimaryAttribute.Agility, inputs.ItemPrimary),
            itemIntelligence: ItemBonusForAttribute(inputs.Class, PrimaryAttribute.Intelligence, inputs.ItemPrimary));

        var mainStat = CharacterStatsCalculator.ResolveMainStat(
            inputs.Class, strength, agility, intelligence);
        var maxHp = CharacterStatsCalculator.CalculateHp(
            inputs.Class, inputs.Level, mainStat, itemVitality: inputs.ItemVitality);

        var damage = CharacterStatsCalculator.CalculateDamageRange(
            inputs.Class, inputs.Level, strength, agility, intelligence, inputs.WeaponMin, inputs.WeaponMax);

        var critPoints = CombatBalanceConstants.CritChanceLevel - 1;
        var critChance = CharacterStatsCalculator.CalculateCritChancePercent(
            inputs.Level, critPoints, itemCritPoints: inputs.ItemCritPoints);
        var critDamage = CharacterStatsCalculator.CalculateCritDamagePercent(
            inputs.Level, agility, itemCritDamage: inputs.ItemCritDamage);

        var profile = CharacterClassDefinitions.Profiles[inputs.Class];

        var armorPercent = ResolveArmorPercent(kind, inputs, profile);

        return new CombatantSnapshot(
            Guid.NewGuid(),
            kind,
            name,
            inputs.Level,
            strength,
            agility,
            intelligence,
            maxHp,
            damage,
            critChance,
            critDamage,
            inputs.Class,
            profile.DodgeChancePercent,
            profile.PrimaryAttribute,
            armorPercent,
            profile.ArmorPierceChancePercent);
    }

    private static int ResolveArmorPercent(
        CombatantKind kind, ClassLoadoutInputs inputs, CharacterClassProfile profile)
    {
        if (kind == CombatantKind.Character)
            return CharacterStatsCalculator.CalculateDefensePercent(
                inputs.Class, inputs.Level, inputs.ArmorInput);

        return Math.Clamp(inputs.ArmorInput, 0, profile.ArmorPercent);
    }

    private sealed record ItemBonuses(int Primary, int Vitality, int CritPoints, int CritDamage);

    private static ItemBonuses LegendaryItemBonuses(int level) =>
        new(
            Primary: ScaledTotal(CombatBalanceConstants.PrimaryPerSlotPerLevel, level),
            Vitality: ScaledTotal(CombatBalanceConstants.VitalityPerSlotPerLevel, level),
            CritPoints: ScaledTotal(CombatBalanceConstants.CritChancePerSlotPerLevel, level),
            CritDamage: ScaledTotal(CombatBalanceConstants.CritDamagePerSlotPerLevel, level));

    private static int ScaledTotal(double perSlotPerLevel, int level) =>
        (int)Math.Floor(
            perSlotPerLevel
            * level
            * CombatBalanceConstants.LegendaryMultiplier
            * CombatBalanceConstants.ItemSlots);

    private static (int Strength, int Agility, int Intelligence) BoughtLevels(
        CharacterClass characterClass, int level)
    {
        var primary = CharacterClassDefinitions.Profiles[characterClass].PrimaryAttribute;
        var primaryBoughtLevels = 1 + CombatBalanceConstants.PrimaryAttributePointsPerLevel * (level - 1);
        var secondaryBoughtLevels = 1 + CombatBalanceConstants.SecondaryAttributePointsPerLevel * (level - 1);

        var str = secondaryBoughtLevels;
        var agi = secondaryBoughtLevels;
        var intel = secondaryBoughtLevels;
        switch (primary)
        {
            case PrimaryAttribute.Strength: str = primaryBoughtLevels; break;
            case PrimaryAttribute.Agility: agi = primaryBoughtLevels; break;
            case PrimaryAttribute.Intelligence: intel = primaryBoughtLevels; break;
        }

        return (str, agi, intel);
    }

    private static int ItemBonusForAttribute(
        CharacterClass characterClass, PrimaryAttribute attribute, int primaryItemBonus) =>
        CharacterClassDefinitions.Profiles[characterClass].PrimaryAttribute == attribute ? primaryItemBonus : 0;

    private static (int Min, int Max) EffectiveWeaponRange(CharacterClass characterClass, int level)
    {
        var legendaryWeapon = ItemGenerator.Generate(
            level,
            characterClass,
            ItemRarity.Legendary,
            ItemSlot.Weapon,
            new MaxRollRandomSource());

        var damage = legendaryWeapon.WeaponDamage!;
        return (damage.Min, damage.Max);
    }
}
