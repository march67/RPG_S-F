using BackBase.Domain.Constants;
using BackBase.Domain.Entities;
using BackBase.Domain.Enums;
using BackBase.Domain.Services;

namespace BackBase.Application.DTOs.Output;

public sealed record CharacterOutput(
    Guid Id,
    string Name,
    CharacterClass Class,
    int Level,
    long Xp,
    long Gold,
    int Strength,
    int Agility,
    int Intelligence,
    int Hp,
    string HpFormula,
    DamageRangeOutput Damage,
    int DefensePercent,
    string DefenseFormula,
    int CritChancePercent,
    string CritChanceFormula,
    int CritDamagePercent,
    string CritDamageFormula,
    CritDamageVariablesOutput CritDamageVariables,
    UpgradeCostsOutput UpgradeCosts,
    CharacterEnergyOutput Energy,
    LevelProgressionOutput LevelProgression)
{
    public static CharacterOutput FromEntity(Character character, DateTime utcNow)
    {
        var bonuses = character.GetEquipmentBonuses();

        var (strength, agility, intelligence) = CharacterStatsCalculator.ResolveAttributes(
            character.Class,
            character.StrengthLevel,
            character.AgilityLevel,
            character.IntelligenceLevel,
            itemStrength: bonuses.Strength,
            itemAgility: bonuses.Agility,
            itemIntelligence: bonuses.Intelligence);

        var mainStat = CharacterStatsCalculator.ResolveMainStat(character.Class, strength, agility, intelligence);

        var hp = CharacterStatsCalculator.CalculateHp(
            character.Class,
            character.Level,
            mainStat,
            itemVitality: bonuses.Vitality);

        var damage = CharacterStatsCalculator.CalculateDamageRange(
            character.Class,
            character.Level,
            strength,
            agility,
            intelligence,
            bonuses.WeaponMin,
            bonuses.WeaponMax);

        var defensePercent = CharacterStatsCalculator.CalculateDefensePercent(
            character.Class, character.Level, bonuses.EquipmentDefense);
        var critChancePercent = CharacterStatsCalculator.CalculateCritChancePercent(
            character.Level, character.CritChanceLevel - 1, itemCritPoints: bonuses.CritPoints);
        var critDamagePercent = CharacterStatsCalculator.CalculateCritDamagePercent(
            character.Level, agility, bonuses.CritDamage);

        var costs = UpgradeCostsCalculator.For(character);
        var upgradeCosts = new UpgradeCostsOutput(
            costs.Strength, costs.Agility, costs.Intelligence, costs.CritChance);

        return new CharacterOutput(
            character.Id,
            character.Name,
            character.Class,
            character.Level,
            character.Xp,
            character.Gold,
            strength,
            agility,
            intelligence,
            hp,
            DerivedStatsFormulas.HpFormulaTemplate,
            new DamageRangeOutput(damage.Min, damage.Max, DerivedStatsFormulas.DamageFormulaTemplate),
            defensePercent,
            DerivedStatsFormulas.DefenseFormulaTemplate,
            critChancePercent,
            DerivedStatsFormulas.CritChanceFormulaTemplate,
            critDamagePercent,
            DerivedStatsFormulas.CritDamageFormulaTemplate,
            new CritDamageVariablesOutput(agility, bonuses.CritDamage, character.Level),
            upgradeCosts,
            CharacterEnergyOutput.FromValueObject(character.EnergyAt(utcNow)),
            LevelProgressionOutput.FromEntity(character));
    }
}
