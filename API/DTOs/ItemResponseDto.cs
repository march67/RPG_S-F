using BackBase.Domain.Enums;

namespace BackBase.API.DTOs;

public sealed record ItemResponseDto(
    Guid Id,
    Guid CharacterId,
    CharacterClass Class,
    ItemSlot Slot,
    ItemRarity Rarity,
    int Level,
    WeaponDamageResponseDto? WeaponDamage,
    IReadOnlyList<ItemStatBonusResponseDto> Stats,
    bool IsEquipped);
