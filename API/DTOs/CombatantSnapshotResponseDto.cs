using BackBase.Application.DTOs.Output;
using BackBase.Domain.Enums;

namespace BackBase.API.DTOs;

public sealed record CombatantSnapshotResponseDto(
    Guid Id,
    CombatantKind Kind,
    string Name,
    int Level,
    int Agility,
    int MaxHp,
    int DamageMin,
    int DamageMax,
    int CritChancePercent,
    int CritDamagePercent,
    CharacterClass Class,
    int DodgeChancePercent)
{
    public static CombatantSnapshotResponseDto FromOutput(CombatantSnapshotOutput output) =>
        new(output.Id, output.Kind, output.Name, output.Level, output.Agility,
            output.MaxHp, output.DamageMin, output.DamageMax,
            output.CritChancePercent, output.CritDamagePercent,
            output.Class, output.DodgeChancePercent);
}
