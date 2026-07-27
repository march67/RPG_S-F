using BackBase.Application.DTOs.Output;

namespace BackBase.API.DTOs;

public sealed record CharacterEnergyResponseDto(
    int Current,
    int Max,
    int RegenIntervalSeconds,
    DateTime EnergyUpdatedAt,
    int EnergySnapshot,
    DateTime? NextPointAt,
    DateTime? FullAt)
{
    public static CharacterEnergyResponseDto FromOutput(CharacterEnergyOutput output) =>
        new(
            output.Current,
            output.Max,
            output.RegenIntervalSeconds,
            output.EnergyUpdatedAt,
            output.EnergySnapshot,
            output.NextPointAt,
            output.FullAt);
}
