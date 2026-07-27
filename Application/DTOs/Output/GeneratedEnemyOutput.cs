using BackBase.Domain.Enums;
using BackBase.Domain.ValueObjects;

namespace BackBase.Application.DTOs.Output;

public sealed record GeneratedEnemyOutput(
    string Name,
    CharacterClass Class,
    int Level,
    int Strength,
    int Agility,
    int Intelligence,
    int Hp,
    DamageRangeOutput Damage,
    int DefensePercent,
    int CritChancePercent,
    int CritDamagePercent,
    int Armor)
{
    public static GeneratedEnemyOutput FromGenerated(GeneratedEnemy enemy)
    {
        var stats = EnemyStatProjection.Compute(
            enemy.Class,
            enemy.Level,
            enemy.StrengthLevel,
            enemy.AgilityLevel,
            enemy.IntelligenceLevel,
            enemy.CritChanceLevel,
            enemy.Armor);

        return new GeneratedEnemyOutput(
            enemy.Name,
            enemy.Class,
            enemy.Level,
            stats.Strength,
            stats.Agility,
            stats.Intelligence,
            stats.Hp,
            stats.Damage,
            stats.DefensePercent,
            stats.CritChancePercent,
            stats.CritDamagePercent,
            enemy.Armor);
    }
}
