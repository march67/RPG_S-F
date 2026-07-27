using BackBase.Domain.Enums;
using BackBase.Domain.ValueObjects;

namespace BackBase.Application.DTOs.Output;

public sealed record CombatantSnapshotOutput(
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
    public static CombatantSnapshotOutput FromSnapshot(CombatantSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return new CombatantSnapshotOutput(
            snapshot.Id,
            snapshot.Kind,
            snapshot.Name,
            snapshot.Level,
            snapshot.Agility,
            snapshot.MaxHp,
            snapshot.DamageRange.Min,
            snapshot.DamageRange.Max,
            snapshot.CritChancePercent,
            snapshot.CritDamagePercent,
            snapshot.Class,
            snapshot.DodgeChancePercent);
    }
}
