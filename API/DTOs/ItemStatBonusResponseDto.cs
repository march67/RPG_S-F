using BackBase.Domain.Enums;

namespace BackBase.API.DTOs;

public sealed record ItemStatBonusResponseDto(ItemStatType StatType, int Value);
