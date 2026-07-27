namespace BackBase.API.Mappings;

using BackBase.API.DTOs;
using BackBase.Application.DTOs.Output;

public static class ItemMapper
{
    public static ItemResponseDto ToItemResponseDto(this ItemOutput output) =>
        new(
            output.Id,
            output.CharacterId,
            output.Class,
            output.Slot,
            output.Rarity,
            output.Level,
            output.WeaponDamage is null ? null : new WeaponDamageResponseDto(output.WeaponDamage.Min, output.WeaponDamage.Max),
            output.Stats.Select(s => new ItemStatBonusResponseDto(s.StatType, s.Value)).ToList(),
            output.IsEquipped);
}
