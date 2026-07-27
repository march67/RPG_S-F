namespace BackBase.Application.DTOs.Output;

public sealed record UpgradeCostsOutput(
    long StrengthCost,
    long AgilityCost,
    long IntelligenceCost,
    long CritChanceCost);
