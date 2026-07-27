using BackBase.Domain.Enums;

namespace BackBase.Application.DTOs.Output;

public sealed record ItemStatBonusOutput(ItemStatType StatType, int Value);
