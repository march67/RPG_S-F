using BackBase.Domain.ValueObjects;

namespace BackBase.Application.DTOs.Output;

public sealed record CharacterEnergyOutput(
    int Current,
    int Max,
    int RegenIntervalSeconds,
    DateTime EnergyUpdatedAt,
    int EnergySnapshot,
    DateTime? NextPointAt,
    DateTime? FullAt)
{
    public static CharacterEnergyOutput FromValueObject(CharacterEnergy energy) =>
        new(
            energy.Current,
            energy.Max,
            energy.RegenIntervalSeconds,
            energy.EnergyUpdatedAt,
            energy.EnergySnapshot,
            energy.NextPointAt,
            energy.FullAt);
}
