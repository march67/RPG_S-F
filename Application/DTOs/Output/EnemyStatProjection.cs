using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Services;

namespace BackBase.Application.DTOs.Output;

public readonly record struct EnemyStatProjection(
    int Strength,
    int Agility,
    int Intelligence,
    int Hp,
    DamageRangeOutput Damage,
    int DefensePercent,
    int CritChancePercent,
    int CritDamagePercent)
{
    public static EnemyStatProjection Compute(
        CharacterClass characterClass,
        int level,
        int strengthLevel,
        int agilityLevel,
        int intelligenceLevel,
        int critChanceLevel,
        int armor)
    {
        var (strength, agility, intelligence) = CharacterStatsCalculator.ResolveAttributes(
            characterClass,
            strengthLevel,
            agilityLevel,
            intelligenceLevel);

        var mainStat = CharacterStatsCalculator.ResolveMainStat(characterClass, strength, agility, intelligence);

        var hp = CharacterStatsCalculator.CalculateHp(characterClass, level, mainStat);

        var (weaponDamageMin, weaponDamageMax) = CharacterStatsCalculator.ResolveEnemyWeaponDamage(level);

        var damage = CharacterStatsCalculator.CalculateDamageRange(
            characterClass,
            level,
            strength,
            agility,
            intelligence,
            weaponDamageMin,
            weaponDamageMax);

        var profile = CharacterClassDefinitions.Profiles[characterClass];
        var defensePercent = Math.Clamp(armor, 0, profile.ArmorPercent);

        var critChancePercent = CharacterStatsCalculator.CalculateCritChancePercent(
            level, critChanceLevel - 1);
        var critDamagePercent = CharacterStatsCalculator.CalculateCritDamagePercent(
            level, agility, DerivedStatsFormulas.NoItemBonus);

        return new EnemyStatProjection(
            strength,
            agility,
            intelligence,
            hp,
            new DamageRangeOutput(damage.Min, damage.Max, DerivedStatsFormulas.DamageFormulaTemplate),
            defensePercent,
            critChancePercent,
            critDamagePercent);
    }
}
