using BackBase.Application.DTOs.Output;
using BackBase.Domain.Enums;

namespace BackBase.API.DTOs;

public sealed record EnemyResponseDto(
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
    DamageRangeResponseDto Damage,
    int DefensePercent,
    string DefenseFormula,
    int CritChancePercent,
    string CritChanceFormula,
    int CritDamagePercent,
    string CritDamageFormula,
    CritDamageVariablesResponseDto CritDamageVariables,
    int Armor)
{
    public static EnemyResponseDto FromOutput(EnemyOutput output) =>
        new(output.Id, output.Name, output.Description, output.Class, output.Level,
            output.Strength, output.Agility, output.Intelligence, output.Hp, output.HpFormula,
            new DamageRangeResponseDto(output.Damage.Min, output.Damage.Max, output.Damage.Formula),
            output.DefensePercent, output.DefenseFormula,
            output.CritChancePercent, output.CritChanceFormula,
            output.CritDamagePercent, output.CritDamageFormula,
            CritDamageVariablesResponseDto.FromOutput(output.CritDamageVariables),
            output.Armor);
}
