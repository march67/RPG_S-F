using BackBase.Domain.Enums;

namespace BackBase.API.DTOs;

public sealed record TestGrantItemRequestDto(ItemRarity Rarity, ItemSlot Slot);
