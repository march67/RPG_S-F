using BackBase.Domain.Common;
using BackBase.Domain.Constants;
using BackBase.Domain.Entities;
using BackBase.Domain.Enums;
using BackBase.Domain.Interfaces;
using BackBase.Domain.Services;

namespace BackBase.Domain.ValueObjects;

public sealed record CombatantSnapshot(
    Guid Id,
    CombatantKind Kind,
    string Name,
    int Level,
    int Strength,
    int Agility,
    int Intelligence,
    int MaxHp,
    DamageRange DamageRange,
    int CritChancePercent,
    int CritDamagePercent,
    CharacterClass Class,
    int DodgeChancePercent,
    PrimaryAttribute PrimaryAttribute,
    int ArmorPercent,
    int ArmorPierceChancePercent)
{
    public int AttributeValue(PrimaryAttribute attribute) => attribute switch
    {
        PrimaryAttribute.Strength => Strength,
        PrimaryAttribute.Agility => Agility,
        PrimaryAttribute.Intelligence => Intelligence,
        _ => throw new DomainException(CommonDomainErrors.UnknownPrimaryAttribute)
    };

    public static CombatantSnapshot FromCharacter(Character character)
    {
        ArgumentNullException.ThrowIfNull(character);
        var bonuses = character.GetEquipmentBonuses();
        return Build(character, character.Id, character.Name, CombatantKind.Character, bonuses);
    }

    public static CombatantSnapshot FromEnemy(Enemy enemy)
    {
        ArgumentNullException.ThrowIfNull(enemy);
        return Build(enemy, enemy.Id, enemy.Name, CombatantKind.Enemy, EquipmentBonuses.Empty);
    }

    public static CombatantSnapshot FromGeneratedEnemy(GeneratedEnemy enemy)
    {
        ArgumentNullException.ThrowIfNull(enemy);
        return Build(enemy, Guid.CreateVersion7(), enemy.Name, CombatantKind.Enemy, EquipmentBonuses.Empty);
    }

    private static CombatantSnapshot Build(
        ICombatantStats source,
        Guid id,
        string name,
        CombatantKind kind,
        EquipmentBonuses bonuses)
    {
        var (strength, agility, intelligence) = CharacterStatsCalculator.ResolveAttributes(
            source.Class,
            source.StrengthLevel,
            source.AgilityLevel,
            source.IntelligenceLevel,
            itemStrength: bonuses.Strength,
            itemAgility: bonuses.Agility,
            itemIntelligence: bonuses.Intelligence);

        var mainStat = CharacterStatsCalculator.ResolveMainStat(source.Class, strength, agility, intelligence);

        var maxHp = CharacterStatsCalculator.CalculateHp(
            source.Class,
            source.Level,
            mainStat,
            itemVitality: bonuses.Vitality);

        var (weaponDamageMin, weaponDamageMax) = ResolveWeaponDamage(kind, source.Level, bonuses);

        var damageRange = CharacterStatsCalculator.CalculateDamageRange(
            source.Class,
            source.Level,
            strength,
            agility,
            intelligence,
            weaponDamageMin,
            weaponDamageMax);

        var critChancePercent = CharacterStatsCalculator.CalculateCritChancePercent(
            source.Level,
            source.CritChanceLevel - 1,
            itemCritPoints: bonuses.CritPoints);

        var critDamagePercent = CharacterStatsCalculator.CalculateCritDamagePercent(
            source.Level, agility, bonuses.CritDamage);

        var classProfile = CharacterClassDefinitions.Profiles[source.Class];

        var armorPercent = ResolveArmorPercent(kind, source, classProfile, bonuses);

        return new CombatantSnapshot(
            id,
            kind,
            name,
            source.Level,
            strength,
            agility,
            intelligence,
            maxHp,
            damageRange,
            critChancePercent,
            critDamagePercent,
            source.Class,
            classProfile.DodgeChancePercent,
            classProfile.PrimaryAttribute,
            armorPercent,
            classProfile.ArmorPierceChancePercent);
    }

    private static int ResolveArmorPercent(
        CombatantKind kind,
        ICombatantStats source,
        CharacterClassProfile classProfile,
        EquipmentBonuses bonuses)
    {
        if (kind == CombatantKind.Character)
            return CharacterStatsCalculator.CalculateDefensePercent(
                source.Class, source.Level, bonuses.EquipmentDefense);

        return Math.Clamp(source.Armor, 0, classProfile.ArmorPercent);
    }

    private static (int Min, int Max) ResolveWeaponDamage(CombatantKind kind, int level, EquipmentBonuses bonuses)
    {
        if (kind != CombatantKind.Enemy)
            return (bonuses.WeaponMin, bonuses.WeaponMax);

        return CharacterStatsCalculator.ResolveEnemyWeaponDamage(level);
    }
}
