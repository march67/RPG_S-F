using BackBase.Application.DTOs.Output;
using BackBase.Domain.Enums;

namespace BackBase.API.DTOs;

public sealed record CharacterResponseDto(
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
    DamageRangeResponseDto Damage,
    int DefensePercent,
    string DefenseFormula,
    int CritChancePercent,
    string CritChanceFormula,
    int CritDamagePercent,
    string CritDamageFormula,
    CritDamageVariablesResponseDto CritDamageVariables,
    UpgradeCostsResponseDto UpgradeCosts,
    CharacterEnergyResponseDto Energy,
    LevelProgressionResponseDto LevelProgression)
{
    public static CharacterResponseDto FromOutput(CharacterOutput output) =>
        new(output.Id, output.Name, output.Class, output.Level, output.Xp, output.Gold,
            output.Strength, output.Agility, output.Intelligence, output.Hp, output.HpFormula,
            new DamageRangeResponseDto(output.Damage.Min, output.Damage.Max, output.Damage.Formula),
            output.DefensePercent, output.DefenseFormula,
            output.CritChancePercent, output.CritChanceFormula,
            output.CritDamagePercent, output.CritDamageFormula,
            CritDamageVariablesResponseDto.FromOutput(output.CritDamageVariables),
            UpgradeCostsResponseDto.FromOutput(output.UpgradeCosts),
            CharacterEnergyResponseDto.FromOutput(output.Energy),
            LevelProgressionResponseDto.FromOutput(output.LevelProgression));
}
