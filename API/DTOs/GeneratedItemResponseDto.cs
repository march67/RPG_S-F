using BackBase.Application.DTOs.Output;
using BackBase.Domain.Enums;

namespace BackBase.API.DTOs;

public sealed record GeneratedItemResponseDto(
    int Level,
    CharacterClass CharacterClass,
    ItemRarity Rarity,
    ItemSlot Slot,
    WeaponDamageResponseDto? WeaponDamage,
    IReadOnlyList<ItemStatBonusResponseDto> Stats)
{
    public static GeneratedItemResponseDto FromOutput(GeneratedItemOutput output) =>
        new(
            output.Level,
            output.CharacterClass,
            output.Rarity,
            output.Slot,
            output.WeaponDamage is null ? null : new WeaponDamageResponseDto(output.WeaponDamage.Min, output.WeaponDamage.Max),
            output.Stats.Select(s => new ItemStatBonusResponseDto(s.StatType, s.Value)).ToList());
}
