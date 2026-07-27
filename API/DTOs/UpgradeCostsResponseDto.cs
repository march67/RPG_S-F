using BackBase.Application.DTOs.Output;

namespace BackBase.API.DTOs;

public sealed record UpgradeCostsResponseDto(
    long StrengthCost,
    long AgilityCost,
    long IntelligenceCost,
    long CritChanceCost)
{
    public static UpgradeCostsResponseDto FromOutput(UpgradeCostsOutput output) =>
        new(output.StrengthCost, output.AgilityCost, output.IntelligenceCost, output.CritChanceCost);
}
