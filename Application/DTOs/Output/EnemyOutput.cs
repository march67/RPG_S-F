using BackBase.Domain.Constants;
using BackBase.Domain.Entities;
using BackBase.Domain.Enums;

namespace BackBase.Application.DTOs.Output;

public sealed record EnemyOutput(
    Guid Id,
    string Name,
    string? Description,
    CharacterClass Class,
    int Level,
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
    int Armor)
{
    public static EnemyOutput FromEntity(Enemy enemy)
    {
        var stats = EnemyStatProjection.Compute(
            enemy.Class,
            enemy.Level,
            enemy.StrengthLevel,
            enemy.AgilityLevel,
            enemy.IntelligenceLevel,
            enemy.CritChanceLevel,
            enemy.Armor);

        return new EnemyOutput(
            enemy.Id,
            enemy.Name,
            enemy.Description,
            enemy.Class,
            enemy.Level,
            stats.Strength,
            stats.Agility,
            stats.Intelligence,
            stats.Hp,
            DerivedStatsFormulas.HpFormulaTemplate,
            stats.Damage,
            stats.DefensePercent,
            DerivedStatsFormulas.EnemyDefenseFormulaTemplate,
            stats.CritChancePercent,
            DerivedStatsFormulas.CritChanceFormulaTemplate,
            stats.CritDamagePercent,
            DerivedStatsFormulas.CritDamageFormulaTemplate,
            new CritDamageVariablesOutput(stats.Agility, DerivedStatsFormulas.NoItemBonus, enemy.Level),
            enemy.Armor);
    }
}
