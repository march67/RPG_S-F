using BackBase.Application.DTOs.Output;
using BackBase.Domain.Enums;

namespace BackBase.API.DTOs;

public sealed record GeneratedEnemyResponseDto(
    string Name,
    CharacterClass Class,
    int Level,
    int Strength,
    int Agility,
    int Intelligence,
    int Hp,
    DamageRangeResponseDto Damage,
    int DefensePercent,
    int CritChancePercent,
    int CritDamagePercent,
    int Armor)
{
    public static GeneratedEnemyResponseDto FromOutput(GeneratedEnemyOutput output) =>
        new(
            output.Name,
            output.Class,
            output.Level,
            output.Strength,
            output.Agility,
            output.Intelligence,
            output.Hp,
            new DamageRangeResponseDto(output.Damage.Min, output.Damage.Max, output.Damage.Formula),
            output.DefensePercent,
            output.CritChancePercent,
            output.CritDamagePercent,
            output.Armor);
}
