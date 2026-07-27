namespace BackBase.Domain.ValueObjects;

public sealed record CharacterEnergy(
    int Current,
    int Max,
    int RegenIntervalSeconds,
    DateTime EnergyUpdatedAt,
    int EnergySnapshot,
    DateTime? NextPointAt,
    DateTime? FullAt);
